from work import *
from start import start
import subprocess

ZONE='Overworld.17.7.0'
GAME='c6079358f8fc4e4d83fd8416612932e3'
STILL=(41,4)
BOX=(40,3)
LANDING=(41,3)
PLAN='PlanFieldPickup|'

def layout(name):
    v=call('field-layout',name)
    print(name,{k:v[k] for k in ('tick','x','y','hp','plan','stock','routeProbe')},flush=True)
    return v

def menu(label):
    return aims(work(*STILL,label),KIT,by_prefix(PLAN))

def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda x:not x['playing'] and x['root'] is None,55)

def archive(label,source):
    back_out()
    keys('F5')
    subprocess.run([sys.executable,'archive.py',label,source+'.json',GAME],check=True,stdout=subprocess.DEVNULL)

def make_plan(label):
    m=menu(label+'-offer')
    assert m['target']==KIT and not any(r['Command'].startswith('AssignFieldGuard|') for r in m['rows']),m
    choose(m,by_prefix(PLAN),label+'-offer')
    back_out()
    v=layout(label)
    assert v['plan']['box']=='15190' and v['plan']['owner']=='2699' and (v['plan']['LoadingX'],v['plan']['LoadingY'])==LANDING,v
    assert not v['intakeOrGuard'] and all(x['assigned'] is None for x in v['wildlife']),v
    return v

def first():
    start('fork-placed','fresh-start',ZONE)
    before=layout('installed-baseline-continue')
    assert before['tick']==5030 and before['plan'] is None and before['stillPosition']==list(STILL) and before['boxPosition']==list(BOX),before
    planned=make_plan('01-plan-for-the-cold-still')
    assert planned['tick']==before['tick'] and planned['stock']==[] and planned['drams']==before['drams'],planned
    m=menu('cold-still-with-draft')
    choose(m,'Examine')
    keys('Tab')
    doc=call('read-ui','pickup-access-document')
    access=next(s for s in doc['sections'] if s['Heading']=='Pickup access')
    assert access['DetailsOnly'] and 'West: blocked' in access['Text'],doc
    for _ in range(doc['count']):
        if 'PICKUP ACCESS' in doc['lines']: break
        keys('RightArrow')
        doc=call('read-ui','pickup-access-visible')
    assert 'PICKUP ACCESS' in doc['lines'],doc
    snap('02-loading-approaches')
    back_out()

    survey=call('grid')
    dry=next(((x,y) for x,y in ((34,7),(35,8),(35,9),(34,9),(33,7),(33,8))
              if survey['rows'][y][x]=='.'),(35,7))
    walk(*dry,'walk-to-the-separate-mire')
    quote='FillLiquidVessel|13481|bog-mire'
    source=aims(work(34,8,'main-cut-mire-menu'),'13481',quote)
    fill=choose(source,quote)
    assert fill['via']==FLASK,fill
    back_out()
    drawn=state('separate-mire-drawn')
    assert obj(drawn,FLASK)['volume']==12 and obj(drawn,'13481')['volume']==32,drawn
    assert obj(drawn,'15135')['volume']==obj(drawn,'15136')['volume']==12,drawn

    walk(39,4,'put-the-heat-off-the-loading-square')
    pack_action(TORCH,'drop','exact-torch-drop')
    walk(*LANDING,'return-to-the-still')
    ready=state('still-with-real-heat')
    assert obj(ready,TORCH)['flame'] and obj(ready,TORCH)['fuel']>=10,ready
    m=menu('one-bake-quote')
    choose(m,by_prefix(f'BakeClay|{FLASK}|12'), '03-bake-the-fire-clay')
    back_out()
    after=state('exact-baked-fire-clay')
    assert obj(after,FLASK)['volume']==4,after
    clay=next(o for o in after['objects'] if o['BlueprintName']=='FireClay' and o['held']==after['actor'])
    pack_action(clay['ID'],lambda row:row['command']=='put_container' and 'camp box' in row['display'].lower(),'clay-to-exact-box-menu')
    stored=layout('fire-clay-in-planned-box')
    assert [x['ID'] for x in stored['stock']]==[clay['ID']] and stored['clayInPack']==[],stored
    assert stored['plan']==planned['plan'] and stored['drams']==before['drams'],stored
    assert stored['routeProbe']==28 and stored['routeUsesSouthDoor'],stored
    archive('StockedDraft','fresh-start')
    stop()

def finish():
    start('fork-fresh','fresh-start-continued',ZONE)
    before=layout('same-stock-through-continue')
    saved=json.loads((ROOT/'fire-clay-in-planned-box.json').read_text())['data']['result']
    for key in ('tick','x','y','hp','drams','plan','stock','routeProbe','placement','boxPosition','stillPosition'):
        assert before[key]==saved[key],(key,before[key],saved[key])
    m=menu('reloaded-still-menu')
    assert any('Pickup survey' in line and 'loading approaches' in line for line in m['status']),m
    snap('04-stocked-draft-after-continue')
    choose(m,by_prefix('TakeUp|'))
    back_out()
    up=layout('took-up-the-same-still')
    assert up['stillPosition'] is None and up['stillOwner']=='2699' and up['stock']==before['stock'],up
    m=work(*STILL,'re-set-the-same-still-menu')
    choose(m,lambda r:r['Command'].startswith('SetDown|') and r['Command'].endswith('|'+KIT))
    back_out()
    m=menu('old-draft-now-stale')
    assert any('machine placement changed' in line for line in m['status']),m
    assert not any('Pickup survey' in line for line in m['status']),m
    back_out()
    after=make_plan('replanned-the-same-positions')
    assert after['placement']!=before['placement'] and after['stock']==before['stock'],after
    assert after['plan']['Revision']==before['plan']['Revision']+1 and after['routeProbe']==before['routeProbe'],after
    archive('Replanned','fresh-start-continued')
    stop()

if __name__=='__main__':
    try:
        {'first':first,'finish':finish}[sys.argv[1]]()
    finally:
        stop()
