import hashlib
import re
import shutil
from start import start
from caravan_helpers import *

ZONE='Overworld.19.7.0'
SOURCE=ROOT.parent/'TwoFieldSitePreviews20261129/archives/CoverAssigned/receipt.json'
TITLE='Field site draft'

def fork(name, path):
    receipt=json.loads(path.read_text())
    for f,digest in receipt['files'].items():
        assert hashlib.sha256((Path(receipt['archive'])/f).read_bytes()).hexdigest()==digest
    source=(ROOT/'fork-archive.cs').read_text()
    source=re.sub(r'const string checkpoint = ".*?";', f'const string checkpoint = "{receipt["archive"]}";',source,count=1)
    (ROOT/f'{name}.cs').write_text(source)
    print('fork',name,start(name,name,ZONE),flush=True)

def stop():
    call('stop')
    await_ready(lambda v:not v['playing'] and v['root'] is None,55)

def state(name):
    z=call('field-state',name)
    print(name,{k:z[k] for k in ('zone','x','y','tick','hp')},flush=True)
    return z

def entity(state, id):
    return next(e for e in state['local'] if e['ID']==id)

def menu(direction, name):
    keys('C',direction)
    return call('world-actions',name)

def row(menu, prefix, display=None):
    return next(m for m in menu['rows'] if m['Command'].startswith(prefix)
                and not m['IsDisabled'] and (display is None or display in m['Display']))

def select(menu, chosen):
    target=menu['rows'].index(chosen)
    cursor=next(i for i,r in enumerate(menu['rows']) if r['Display']==menu['selected'])
    if target!=cursor:keys(*(['DownArrow' if target>cursor else 'UpArrow']*abs(target-cursor)))

def capture(name):
    current=ROOT/'screens/current.png'
    current.unlink(missing_ok=True)
    call('capture')
    for _ in range(25):
        time.sleep(.12)
        if current.exists() and current.stat().st_size>0:
            time.sleep(.16)
            shutil.copyfile(current,ROOT/f'screens/{name}.png')
            return
    raise RuntimeError('No screenshot produced')

def draft_reader(label, content, shot=None):
    panel=menu('Y',label+'-menu')
    line=next(s for s in panel['status'] if s.startswith(TITLE))
    assert content in line,(content,line)
    keys('X')
    read=call('full-reader',label+'-reader')
    assert read['title']=='braced pump intake' and any(line in s['Text'] for s in read['sections']),read
    if shot:capture(shot)
    keys('Escape')
    back_out()
    return line

def store_sand():
    keys('I')
    view=call('pack-cursor')
    for _ in range(5):
        if view['panel']==1:break
        keys('Tab')
        view=call('pack-cursor')
    assert view['panel']==1
    keys('Slash','S','I','L','V','E','R','Enter')
    view=call('pack-cursor','sand-in-pack')
    assert view['rows'][view['cursor']]['id']=='10241',view
    keys('Enter')
    popup=call('pack-cursor','sand-action-menu')
    index=next(i for i,r in enumerate(popup['actions']) if r['command']=='put_container' and r['display']=='Put in camp box')
    delta=index-popup['popupCursor']
    if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
    keys('Enter')
    back_out()

def initial():
    fork('fork-initial',SOURCE)
    before=state('starting')
    assert before['tick']==5620 and entity(before,'15194')['guard']=='15195'
    box=call('supply-box','one-supplied-box')['ID']
    keys('DownArrow')
    foot=state('ordinary-approach')
    assert (foot['x'],foot['y'])==(15,20) and foot['tick']==before['tick']+10,foot
    keys('UpArrow')
    loading=state('returned-to-loading')
    assert (loading['x'],loading['y'])==(15,19),loading
    place=menu('RightArrow','box-placement-menu')
    choose(place,row(place,'SetDown|','camp box')['Command'])
    back_out()
    installed=state('box-standing')
    assert (entity(installed,box)['x'],entity(installed,box)['y'])==(16,19)
    let=menu('Y','draft-candidates')
    first=row(let,'PlanFieldPickup|','camp box')
    select(let,first)
    selected=call('world-actions','selected-pickup-plan')
    assert selected['selected']==first['Display'] and 'spot under your feet' in first['Hint']
    capture('01-plan-pickup')
    keys('Enter')
    back_out()
    line=draft_reader('planned','loading west of the box','02-draft-roles')
    after=state('planned-state')
    plan=entity(after,'15194')['plan']
    assert after['tick']==installed['tick'] and plan['storage']==box and plan['owner']=='2699'
    assert (plan['LoadingX'],plan['LoadingY'])==(15,19) and all(plan[k] for k in ('loadingGround','machineGround','storageGround'))
    assert entity(after,'15194')['guard']=='15195' and entity(after,'17257')['volume']==60
    store_sand()
    stored=state('stocked-by-normal-action')
    assert entity(stored,box)['contents']==[{'ID':'10241','BlueprintName':'SilverSand','units':1}],stored
    assert not any(e['ID']=='10241' for e in stored['pack'])
    assert entity(stored,'15194')['plan']==plan and entity(stored,'17257')['volume']==60
    keys('F5')
    time.sleep(.65)
    subprocess.run([sys.executable,'archive.py','PlannedAndStocked','fork-initial.json','c6079358f8fc4e4d83fd8416612932e3'],check=True,capture_output=True)
    stop()
    return box,line,stored

def fresh(box,line,stored):
    fork('fork-fresh',ROOT/'archives/PlannedAndStocked/receipt.json')
    again=state('restored')
    assert all(again[k]==stored[k] for k in ('zone','x','y','tick','hp','xp','lastClaim','pack'))
    for target in (box,'15194','15195','17257'):
        assert entity(again,target)==entity(stored,target)
    assert draft_reader('restored','loading west of the box','03-restored-draft')==line
    take=menu('RightArrow','box-take-up')
    choose(take,row(take,'TakeUp|')['Command'])
    back_out()
    carried=state('took-up-stocked-box')
    assert next(e for e in carried['pack'] if e['ID']==box)['contents']==entity(stored,box)['contents']
    assert not any(e['ID']==box for e in carried['local'])
    draft_reader('invalid-placement','storage placement changed','04-storage-moved')
    policy=menu('Y','clear-pickup-plan')
    choose(policy,row(policy,'ClearFieldPickup|')['Command'])
    back_out()
    cleared=state('cleared')
    assert cleared['tick']==carried['tick'] and entity(cleared,'15194')['plan']['storage'] is None
    assert entity(cleared,'15194')['guard']=='15195' and entity(cleared,'17257')['volume']==60
    assert cleared['pack']==carried['pack']
    stop()

if __name__=='__main__':
    for _ in range(45):
        ready=call('compiled')
        if ready['ready'] and not ready['compiling'] and not ready['playing'] and ready['privateRoot'] is None: break
        time.sleep(.6)
    else: raise RuntimeError('Editor has not compiled the pickup draft or is busy')
    try:fresh(*initial())
    finally:
        if call('runtime-ready')['owned']:stop()
