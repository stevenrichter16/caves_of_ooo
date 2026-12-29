import time
from caravan_helpers import call,choose,keys
from harvest_route import archive,state
from start import start
from verify_examine import capture
from play_helpers import await_ready

CIVILIAN = '10070'
BREW = '12639'
STANDARD = '2706'

def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda s:not s['playing'] and s['root'] is None,50)

def patient(s):
    return next(item for item in s['targets'] if item['ID']==CIVILIAN)

def items(s,id):
    return [item for item in s['items'] if item['id']==id]

def interact(direction,receipt):
    keys('C',direction)
    menu=call('world-actions',receipt)
    if any(action['Command']=='PickCell' for action in menu['rows']) and not any(action['Command'].startswith('TreatPatient|') for action in menu['rows']):
        choose(menu,'PickCell')
        picker=call('world-actions',receipt+'-picker')
        if any(action['Command']=='PickTarget:'+CIVILIAN for action in picker['rows']):
            choose(picker,'PickTarget:'+CIVILIAN)
            menu=call('world-actions',receipt)
    assert menu['target']==CIVILIAN and menu['mode']=='WorldActionMenuOpen',menu
    return menu

def confirm():
    start('fork-kesset','mending-start','Overworld.10.10.0')
    before=state('aid-continue-before')
    assert (before['tick'],before['x'],before['y'],before['hp'],patient(before)['hp'])==(3080,37,7,24,13),before
    dose=items(before,BREW)
    assert len(dose)==1 and dose[0]['healing']=='2d4' and not dose[0]['mixed'],before
    standard=items(before,STANDARD)
    assert len(standard)==1 and standard[0]['count']==2,before

    view=interact('UpArrow','aid-ready-menu')
    command='TreatPatient|'+BREW
    assert any(row['Command']==command and not row['IsDisabled'] for row in view['rows']),view
    assert any(row['Command']=='TreatPatient|'+STANDARD and not row['IsDisabled'] for row in view['rows']), view
    time.sleep(.9)
    capture('04-earned-aid-choice.png')
    keys('X')
    reader=call('read-ui','aid-wounded-reader')
    assert reader['open'] and 'wounded' in ' '.join(reader['lines']).lower(),reader
    keys('Escape')
    chooser=interact('UpArrow','aid-ready-menu-reopened')
    assert state('aid-before-exchange')==before
    choose(chooser,command)
    after=state('aid-committed')
    healed=patient(after)['hp']-patient(before)['hp']
    assert 2<=healed<=7 and after['tick']==before['tick']+10,after
    assert after['hp']==before['hp'] and not items(after,BREW) and items(after,STANDARD)==standard,after
    time.sleep(.9)
    capture('05-kesset-treated.png')
    archive('TreatedKesset')
    print('Wounded Kesset healed',healed,'by exact dose 12639. Preserved two standard tonics at',after['tick'],flush=True)
    return after

if __name__=='__main__':
    try:
        result=confirm()
    finally:
        stop()
    try:
        start('fork-treated','mending-finished','Overworld.10.10.0')
        restored=state('aid-fresh-continue')
        assert patient(restored)==patient(result) and restored['items']==result['items'],(restored,result)
        for key in ('tick','x','y','hp','zone'):
            assert restored[key]==result[key],(key,restored,result)
        print('Native fresh Continue retained exact Kesset, HP, stock and tick.',flush=True)
    finally:
        stop()
