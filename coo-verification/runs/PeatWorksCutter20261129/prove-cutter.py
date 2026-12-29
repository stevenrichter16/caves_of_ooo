from pathlib import Path
from work import *
from start import start

GAME = 'c6079358f8fc4e4d83fd8416612932e3'
ZONE = 'Overworld.17.7.0'


def state_route(receipt):
    v = call('cutter-route', receipt)
    print(receipt, {k:v[k] for k in ('tick','version','name','actor','rig','box','ready','at')},
          tuple(len(v[k]) if v[k] is not None else None for k in ('outward','inward')), flush=True)
    return v


def run():
    for _ in range(35):
        status = call('cutter-ready')
        if status['ready'] and not status['compiling'] and not status['playing'] and status['root'] is None:
            break
        time.sleep(.5)
    else:
        raise RuntimeError('Cutter source not ready')
    start('fork-archive', 'fresh-start', 'Overworld.17.5.0')
    local = call('current', 'prior-zone')
    assert local['zone']=='Overworld.17.5.0' and (local['x'],local['y'])==(70,5),local
    keys('LeftShift+Comma')
    atlas = call('current', 'ordinary-atlas')
    assert atlas['zone']=='WorldMap' and (atlas['x'],atlas['y'])==(47,8),atlas
    keys('DownArrow','DownArrow','LeftShift+Period')
    for _ in range(5):
        arrived=call('current','native-first-peat-entry')
        if arrived['zone']==ZONE: break
        time.sleep(.6)
    assert arrived['zone']==ZONE,arrived
    fresh = state_route('cutter-as-generated')
    assert fresh['ready'] and fresh['name']=='Ressa' and fresh['at']==[55,5]
    walk(54,5,'walk-to-ressa-by-the-rig')
    menu=aims(work(55,5,'cutter-menu'),fresh['actor'],'Examine')
    assert menu['target']==fresh['actor'],menu
    keys('X')
    notice=call('read-cutter','cutter-examine')
    assert notice['IsOpen'] and notice['title']=='Ressa' and 'prepared lining clay' in ' '.join(notice['lines']).lower(),notice
    snap('01-ressa-and-the-repair-bill')
    back_out()
    initial=state_route('cutter-ordinary-visit')
    save_here('VisitorSeen', initial['tick'])
    route_pass()

def route_pass():
    controls=call('supply-route-tools','supplied-route-tools')
    box=next(e['ID'] for e in controls if e['BlueprintName']=='CampBox')
    walk(41,2,'reach-side-of-agreed-loading-square')
    place=lambda r:r['Command'].startswith('SetDown|') and r['Command'].endswith('|'+box)
    choose(aims(work(40,3,'box-setup'),box,place),place)
    back_out()
    walk(42,2,'step-off-loading-square')
    before=state_route('cutter-route-before-pumping')
    for attempt in range(2):
        if before['outward'] is not None: break
        print('Landing condition',before['landingDetails'],flush=True)
        keys('Period','Period','Period')
        before=state_route('cutter-route-intact-recheck-'+str(attempt))
    assert before['box']==box and before['outward'] and before['inward'],before['landingDetails']
    assert len(before['outward'])==len(before['inward'])==28
    pools={(p['x'],p['y']):p for p in before['pools']}
    source=pools[(53,3)]
    other=pools[(52,3)]
    assert source['v']==other['v']==12
    walk(53,2,'take-the-pump-to-the-crossing', minimum_health=7)
    command=by_prefix(f"PumpLiquid|{source['ID']}|54|2|")
    choose(aims(work(53,3,'native-crossing-draw'),source['ID'],command), command)
    back_out()
    walk(52,1,'move-off-the-shortcut', minimum_health=7)
    after=state_route('cutter-route-after-pumping')
    assert len(after['outward'])==len(after['inward'])==20 and all(after[k]==before[k] for k in ('actor','rig','box','hp','load','capacity')),(before,after)
    assert all([53,3] in route for route in (after['outward'],after['inward'])),after
    assert any(p==other for p in after['pools']) and any((p['x'],p['y'],p['v'])==(54,2,12) for p in after['pools']),after
    saved=state_route('cutter-before-f5')
    save_here('CutterAtPeat', saved['tick'])

def save_here(label, tick):
    back_out()
    keys('F5')
    root = Path(json.loads((ROOT/'fresh-start.json').read_text())['data']['result']['root'])
    metadata=root/GAME/'Quick.json'
    for _ in range(20):
        if json.loads(metadata.read_text())['Turn']==tick: break
        time.sleep(.2)
    assert json.loads(metadata.read_text())['Turn']==tick
    subprocess.run([sys.executable,'archive.py',label,'fresh-start.json',GAME],check=True,stdout=subprocess.DEVNULL)


def visit():
    start('fork-visit','fresh-start',ZONE)
    saved=json.loads((ROOT/'cutter-ordinary-visit.json').read_text())['data']['result']
    loaded=state_route('visit-after-continue')
    assert all(loaded[k]==saved[k] for k in ('tick','actor','rig','x','y','ready','hp','load','capacity','at')), (saved,loaded)
    route_pass()


def resume():
    start('fork-built','fresh-start-continued',ZONE)
    before=json.loads((ROOT/'cutter-before-f5.json').read_text())['data']['result']
    after=state_route('cutter-after-continue')
    assert after==before,(before,after)


if __name__=='__main__':
    try:
        {'first':run, 'visit':visit, 'resume':resume}[sys.argv[1]]()
    finally:
        if call('runtime-ready')['owned']:
            call('stop')
            await_ready(lambda v:not v['playing'] and v['root'] is None,55)
