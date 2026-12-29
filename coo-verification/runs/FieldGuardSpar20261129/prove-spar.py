from caravan_helpers import *
from start import start
import shutil

game='c6079358f8fc4e4d83fd8416612932e3'
region='Overworld.19.7.0'

def menu(direction, receipt):
    keys('C',direction)
    return call('world-actions',receipt)

def row(view,prefix):
    return next(a['Command'] for a in view['rows'] if a['Command'].startswith(prefix) and not a['IsDisabled'])

def state(name):
    return call('field-state',name)

def entity(snapshot, ident):
    return next(item for item in snapshot['local'] if item['ID']==ident)

def capture(name):
    p=ROOT/'screens/current.png'
    p.unlink(missing_ok=True)
    call('capture')
    for _ in range(45):
        time.sleep(.18)
        if p.exists() and p.stat().st_size>0:
            time.sleep(.15)
            shutil.copyfile(p,ROOT/'screens'/f'{name}.png')
            return
    raise RuntimeError('No screenshot '+name)

def finish():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda v:not v['playing'] and v['root'] is None,60)

def archive(label, receipt):
    keys('F5')
    time.sleep(.55)
    subprocess.run([sys.executable,str(ROOT/'archive.py'),label,receipt+'.json',game],check=True)

def wait_editor():
    for _ in range(50):
        value=call('compiled')
        if value['ready'] and not value['compiling'] and not value['playing'] and value['privateRoot'] is None:
            return
        time.sleep(.8)
    raise RuntimeError(('Spar assembly not ready',value))

def run_branch(extended):
    name='fitted' if extended else 'ordinary'
    receipt=name+'-start'
    try:
        start('fork-archive',receipt,region)
        initial=state(name+'-before')
        assert initial['tick']==5650 and (initial['x'],initial['y'])==(15,19),initial
        assert entity(initial,'15195')['extended'] is False and entity(initial,'15194')['guard']=='15195',initial
        timber=call('supply-timber',name+'-supplied-timber')['ID']
        if extended:
            choices=menu('B','spar-offer')
            print('Fit rows',[(a['Display'],a['Hint']) for a in choices['rows']],flush=True)
            capture('01-spar-offer')
            choose(choices,row(choices,'FitFieldGuardSpar|'))
            back_out()
        else:
            keys('Period')
        trial=state(name+'-receipt')
        assert trial['tick']==initial['tick']+10 and entity(trial,'15195')['extended']==extended,trial
        assert any(item['ID']==timber for item in trial['pack']) != extended, trial

        coverage=menu('Y',name+'-coverage')
        aim='5/5 covered' if extended else '3/5 covered'
        print(name,'coverage',coverage['status'],flush=True)
        assert any(aim in text for text in coverage['status']),coverage
        if extended:
            capture('02-five-observed-contacts')
        back_out()

        frame=menu('B',name+'-move-options')
        movement=next(a for a in frame['rows'] if a['Display']=='move' and not a['IsDisabled'])
        choose(frame,movement['Command'])
        assert call('current')['mode']=='AwaitingDirection',call('current')
        keys('RightArrow','Enter')
        back_out()
        moved=state(name+'-moved')
        assert (entity(moved,'15195')['x'],entity(moved,'15195')['y'])==(15,20),moved
        assert entity(moved,'15195')['extended']==extended and entity(moved,'15194')['guard'] is None,moved
        
        choices=menu('Y',name+'-assign-options')
        choose(choices,row(choices,'AssignFieldGuard|'))
        back_out()
        before=state(name+'-reassigned')
        assert entity(before,'15194')['guard']=='15195' and entity(before,'18104')['target'] is None,before
        choices=menu('Y',name+'-pump-options')
        choose(choices,row(choices,'PumpLiquid|17257|15|18|'))
        back_out()
        reserved=state(name+'-reserve')
        assert entity(reserved,'15194')['reserved']=='18104' and not entity(reserved,'15194')['attacked'],reserved
        assert entity(reserved,'17257')['volume']==40
        outlet=next(item for item in reserved['local'] if item['BlueprintName']=='PouredLiquidPool' and (item['x'],item['y'])==(15,18))
        assert outlet['volume']==20, outlet
        call('pending-audit-geometry',name+'-geometry')
        keys('Period')
        outcome=state(name+'-after')
        brace=entity(outcome,'15194')
        print(name,'native strike',outcome['tick'],brace['hp'],brace['attacked'],brace['stopped'],flush=True)
        assert brace['attacked'] and brace['stopped']==extended and brace['reserved'] is None and brace['spent']=='18104',outcome
        assert (brace['hp']==12 if extended else brace['hp']<12) and outcome['xp']==initial['xp'],outcome
        if extended:
            corpse=next(item for item in outcome['local'] if item['corpseSource']=='18104')
            assert corpse['killer']=='15195' and (corpse['x'],corpse['y'])==(13,19),corpse
        else:
            assert entity(outcome,'18104')['hp']==22
        print('Outcome log',outcome['log'][-5:],flush=True)
        capture('04-fitted-stop' if extended else '03-ordinary-bite')
        if extended:
            archive('FittedOutcome',receipt)
    finally:
        finish()

def fresh():
    try:
        start('fork-fresh','fresh-start',region)
        report=state('fresh-outcome')
        original=json.loads((ROOT/'fitted-after.json').read_text())['data']['result']
        assert all(report[k]==original[k] for k in ('x','y','tick','hp','xp','lastClaim','roster','pack')), report
        for ident in ('15194','15195','17257'):
            a,b=entity(report,ident),entity(original,ident)
            assert all(a[k]==b[k] for k in a if k not in ('visible','goal')), (a,b)
        assert any(item['corpseSource']=='18104' and item['killer']=='15195' for item in report['local'])
        assert entity(report,'15195')['extended'] and entity(report,'15194')['hp']==12
        print('Fresh Continue',report['tick'],(report['x'],report['y']),report['hp'],flush=True)
        keys('L','UpArrow','UpArrow','UpArrow','LeftArrow','Enter','X')
        ui=call('read-ui','fresh-intake-examine')
        assert ui['open'] and ui['title']=='braced pump intake' and ui['tick']==report['tick'],ui
        assert any('The guard stopped a bite' in section['Text'] for section in ui['sections']),ui
        capture('05-intake-after-continue')
    finally:
        finish()

if __name__=='__main__':
    wait_editor()
    mode = sys.argv[1] if len(sys.argv)>1 else 'all'
    if mode == 'fresh':
        fresh()
    else:
        for extended in ((True,) if mode == 'fit' else (False,) if mode == 'ordinary' else (True, False)):
            run_branch(extended)
