from work import *
from start import start

GAME='c6079358f8fc4e4d83fd8416612932e3'
ZONE='Overworld.17.7.0'


def observe(name):
    v=call('cutter-route',name)
    print(name,v['tick'],(v['x'],v['y']),v['actor'],v['box'],v['landingDetails']['clear'],
          {k:len(v[k]) if v[k] is not None else None for k in ('outward','inward')},flush=True)
    return v


def save(label,tick,receipt='fresh-start'):
    back_out()
    assert call('current')['mode']=='Normal'
    keys('F5')
    root=Path(json.loads((ROOT/f'{receipt}.json').read_text())['data']['result']['root'])
    metadata=root/GAME/'Quick.json'
    for _ in range(24):
        d=json.loads(metadata.read_text())
        if d['Turn']==tick: break
        time.sleep(.25)
    assert d['Turn']==tick,d
    subprocess.run([sys.executable,'archive.py',label,receipt+'.json',GAME],check=True,stdout=subprocess.DEVNULL)
    print('Archived',label,tick,flush=True)


def prepare():
    start('fork-visit','fresh-start',ZONE)
    observe('exact-visitor')
    keys('I')
    inventory=call('pack-cursor','ordinary-kit')
    for _ in range(5):
        if inventory['panel']==1: break
        keys('Tab'); inventory=call('pack-cursor','ordinary-kit')
    back_out()
    healing=next((i for i in inventory['rows'] if i['bp']=='HealingTonic'),None)
    if healing:
        used=pack_action(healing['id'],'ApplyTonic','travelers-own-tonic')
        print('Healed by',used,call('current')['hp'],flush=True)
    controls=call('supply-route-tools','supplied-route-tools')
    box=next(e['ID'] for e in controls if e['BlueprintName']=='CampBox')
    walk(41,2,'start-at-the-side')
    put=lambda row:row['Command'].startswith('SetDown|') and row['Command'].endswith('|'+box)
    choose(aims(work(40,3,'place-one-ordinary-box'),box,put),put)
    back_out()
    walk(44,1,'draw-wildlife-away-from-the-landing',minimum_health=8)
    intact=observe('intact-actual-carrier')
    for i in range(6):
        if intact['outward'] is not None and intact['inward'] is not None: break
        print('Natural landing occupants',intact['landingDetails']['occupants'],flush=True)
        if i==2: walk(46,1,'draw-threat-farther',minimum_health=8)
        else: keys('Period','Period')
        intact=observe(f'intact-recheck-{i}')
    assert intact['box']==box and intact['outward'] and intact['inward'],intact['landingDetails']
    assert all(len(intact[path])<33 for path in ('outward','inward'))
    (ROOT/'intact-qualified.json').write_text(json.dumps(intact,indent=2)+'\n')
    save('IntactOpen',intact['tick'])
    return intact


def drain(intact,receipt='fresh-start'):
    pools={(p['x'],p['y']):p for p in intact['pools']}
    source=pools[(53,3)]; sibling=pools[(52,3)]
    assert source['v']==sibling['v']==12
    walk(53,2,'ordinary-walk-to-shallow-crossing',minimum_health=5)
    command=by_prefix(f"PumpLiquid|{source['ID']}|54|2|")
    menu=aims(work(53,3,'clearing-stroke-quote'),source['ID'],command)
    row=choose(menu,command,'01-pump-the-shallow-crossing')
    print('Executed',row['Display'],flush=True)
    back_out()
    keys('DownArrow')
    crossed=call('current','crossed-the-cleared-step')
    assert (crossed['x'],crossed['y'])==(53,3),crossed
    walk(54,6,'leave-the-cleared-route-free',minimum_health=5)
    after=observe('after-drain')
    for i in range(3):
        if after['outward'] is not None and after['inward'] is not None: break
        keys('Period','Period')
        after=observe(f'after-drain-recheck-{i}')
    assert all(after[k]==intact[k] for k in ('actor','rig','box','hp','load','capacity','at'))
    assert any(p==sibling for p in after['pools']) and any((p['x'],p['y'],p['v'])==(54,2,12) for p in after['pools'])
    assert after['outward'] and after['inward'] and all(len(after[k]) < len(intact[k]) for k in ('outward','inward'))
    assert all([53,3] in after[k] for k in ('outward','inward'))
    (ROOT/'drained-qualified.json').write_text(json.dumps(after,indent=2)+'\n')
    save('FloodCleared',after['tick'],receipt)


def resume():
    start('fork-built','fresh-start-continued',ZONE)
    loaded=observe('drained-after-continue')
    expected=json.loads((ROOT/'drained-qualified.json').read_text())
    assert loaded==expected,(loaded,expected)


if __name__=='__main__':
    try:
        if sys.argv[1]=='new': drain(prepare())
        elif sys.argv[1]=='resume': resume()
        elif sys.argv[1]=='drain':
            start('fork-intact','fresh-start',ZONE)
            intact=observe('intact-before-drain-resumed')
            expected=json.loads((ROOT/'intact-qualified.json').read_text())
            assert intact==expected
            drain(intact)
    finally:
        if call('runtime-ready')['owned']:
            call('stop')
            await_ready(lambda v:not v['playing'] and v['root'] is None,55)
