from work import *
from start import start
import subprocess

GAME='c6079358f8fc4e4d83fd8416612932e3'
ZONE='Overworld.17.7.0'

def take_state(label):
    d=call('timber-and-box',label)
    print(label,{k:d[k] for k in ('tick','x','y','hp','drams','load','found')},flush=True)
    return d

def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda x:not x['playing'] and x['root'] is None,55)

def keep_here(label, source, tick):
    back_out()
    assert call('current')['mode'] == 'Normal'
    root = Path(json.loads((ROOT / (source + '.json')).read_text())['data']['result']['root'])
    metadata = root / GAME / 'Quick.json'
    assert json.loads(metadata.read_text())['Turn'] < tick
    for _ in range(4):
        try:
            keys('F5')
            break
        except RuntimeError as err:
            if '"message":null' not in str(err): raise
            time.sleep(.3)
    else:
        raise RuntimeError('The native save key did not reach the sandboxed game')
    for _ in range(24):
        try:
            if json.loads(metadata.read_text())['Turn'] == tick:
                break
        except (OSError, json.JSONDecodeError):
            pass
        time.sleep(.25)
    else:
        raise RuntimeError(f'Normal F5 did not write turn {tick}')
    subprocess.run([sys.executable,'archive.py',label,source+'.json',GAME],check=True,stdout=subprocess.DEVNULL)
    assert json.loads((ROOT/'archives'/label/GAME/'Quick.json').read_text())['Turn'] == tick
    print('Archived fresh native save at', tick, flush=True)

def first():
    start('fork-archive','fresh-start',ZONE)
    old=take_state('before-recipe-run')
    assert not any(e['held']=='2699' for e in old['found']),old
    walk(28,15,'revisit-the-drying-frame')
    choose(work(27,16,'real-timber-harvest'),'Harvest')
    back_out()
    paid=take_state('actual-four-timber')
    timber=next(e for e in paid['found'] if e['BlueprintName']=='SalvagedTimber')
    assert timber['held']=='2699' and timber['units']==4 and timber['weight']==4,paid
    keys('I')
    for _ in range(7):
        if call('pack-cursor')['panel']==4: break
        keys('Tab')
    assert call('pack-cursor')['panel']==4
    keys('P')
    view=call('recipes-view','camp-box-available')
    assert view['subtab']=='Recipes' and view['tick']==paid['tick'],view
    choices=[i for i,row in enumerate(view['rows']) if not row['header']]
    i=next(i for i in choices if view['rows'][i]['name']=='make_camp_box')
    delta=choices.index(i)-choices.index(view['cursor'])
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    row=call('recipes-view','exact-box-craft-row')
    assert row['cursor']==i and not row['rows'][i]['disabled'] and row['rows'][i]['id']==timber['ID'],row
    snap('01-craft-the-box-from-earned-timber')
    keys('Enter')
    back_out()
    made=take_state('crafted-in-the-pack')
    box=next(e for e in made['found'] if e['BlueprintName']=='CampBox')
    assert box['held']=='2699' and box['contents']==[] and box['weight']==12 and not any(e['ID']==timber['ID'] for e in made['found']),made
    assert made['drams']==paid['drams'] and made['load']==paid['load']+8 and made['tick']==paid['tick']+10,made
    walk(41,3,'carry-the-crafted-box-to-the-loading-square')
    choose(work(40,3,'legal-box-placement'),lambda row:row['Command'].startswith('SetDown|') and row['Command'].endswith('|'+box['ID']))
    back_out()
    placed=take_state('exact-crafted-box-placed')
    assert next(e for e in placed['found'] if e['ID']==box['ID'])['xy']==[40,3],placed
    pack_action('10241',lambda r:r['command']=='put_container' and 'camp box' in r['display'].lower(),'store-earlier-earned-silver-sand')
    stocked=take_state('crafted-box-used-for-storage')
    now=next(e for e in stocked['found'] if e['ID']==box['ID'])
    assert now['contents']==[{'ID':'10241','BlueprintName':'SilverSand'}] and now['held'] is None,stocked
    m=aims(work(40,3,'crafted-box-actions'),box['ID'],'OpenContainer')
    assert m['target']==box['ID'],m
    choose(m,'OpenContainer')
    stock=call('pickup-state','actual-open-box')
    assert stock['open'] and any(e['ID']=='10241' for e in stock['items']),stock
    snap('02-use-the-crafted-box')
    keep_here('BuiltBoxVerified', 'fresh-start', stocked['tick'])

def resume():
    start('fork-built','fresh-start-continued',ZONE)
    sealed=take_state('built-box-after-continue')
    before=json.loads((ROOT/'crafted-box-used-for-storage.json').read_text())['data']['result']
    for k in ('tick','x','y','hp','drams','load','found','material'):
        assert sealed[k]==before[k],(k,sealed[k],before[k])

if __name__=='__main__':
    try:
        {'first':first,'resume':resume}[sys.argv[1]]()
    finally:
        stop()
