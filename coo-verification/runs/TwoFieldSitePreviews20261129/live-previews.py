import hashlib
import re
import shutil
from start import start
from caravan_helpers import *

PRIOR=ROOT.parent
RECEIPTS={
    'causeway':PRIOR/'CausewayMawReaction20261129/archives/ControlledAtBank/receipt.json',
    'stump':PRIOR/'FieldGuardAssign20261129/archives/GuardAssigned/receipt.json',
}

def fork(name, receipt, zone):
    data=json.loads(receipt.read_text())
    for filename, expected in data['files'].items():
        assert hashlib.sha256((Path(data['archive'])/filename).read_bytes()).hexdigest()==expected,filename
    source=(ROOT/'fork-archive.cs').read_text()
    source=re.sub(r'const string checkpoint = ".*?";',f'const string checkpoint = "{data["archive"]}";',source,count=1)
    source=re.sub(r'string marker = ".*?";',f'string marker = "{data["game"]}";',source,count=1)
    (ROOT/f'{name}.cs').write_text(source)
    print('fork',name,start(name,name,zone),flush=True)

def stop():
    call('stop')
    return await_ready(lambda v:not v['playing'] and v['root'] is None,55)

def state(label):
    state=call('field-state',label)
    print(label,{k:state[k] for k in ('zone','x','y','hp','tick')},flush=True)
    return state

def menu(direction,label):
    keys('C',direction)
    return call('world-actions',label)

def capture(name):
    path=ROOT/'screens/current.png'
    path.unlink(missing_ok=True)
    call('capture')
    for _ in range(30):
        time.sleep(.12)
        if path.exists() and path.stat().st_size>0:
            time.sleep(.2)
            shutil.copyfile(path,ROOT/'screens'/f'{name}.png')
            return
    raise RuntimeError('No screenshot produced')

def one(data, blueprint, cell=None):
    return next(e for e in data['local'] if e['BlueprintName']==blueprint and (cell is None or (e['x'],e['y'])==cell))

def up_to(view,row):
    cursor=next(i for i, r in enumerate(view['rows']) if r['Display']==view['selected'])
    idx=view['rows'].index(row)
    if cursor!=idx:
        keys(*(['DownArrow' if idx>cursor else 'UpArrow']*abs(idx-cursor)))

def read(direction, label, profile, count, title, screenshot=None):
    view=menu(direction,label+'-menu')
    key=profile+' contact preview'
    print(label,view['status'],flush=True)
    assert any(key in line and count+' covered' in line and 'weakest observed 0/6' in line for line in view['status']),view['status']
    examine=next(row for row in view['rows'] if row['Display'].lower()=='examine')
    choose(view,examine['Command'])
    doc=call('full-reader',label+'-reader')
    print(label,doc['title'],doc['sections'],flush=True)
    assert title.lower() in doc['title'].lower(),doc
    assert any(count+' covered' in s['Text'] for s in doc['sections']),doc
    while not any('covered' in line or 'contact' in line.lower() for line in doc['lines']) and doc['page']+1<doc['count']:
        keys('PageDown')
        doc=call('full-reader',label+'-visible')
    if screenshot: capture(screenshot)
    keys('Escape')
    back_out()
    return view,doc

def causeway(branch, expected, direction, frame_cell, screenshot):
    prefix='fork-causeway-'+branch
    fork(prefix,RECEIPTS['causeway'],'Overworld.19.7.0')
    initial=state(branch+'-initial')
    assert initial['tick']==5600 and initial['lastClaim']==-1
    m=menu(direction,branch+'-placement')
    row=next(r for r in m['rows'] if r['Command'].startswith('SetDown|') and 'camp guard frame' in r['Display'])
    choose(m,row['Command'])
    back_out()
    m=menu('Y',branch+'-assignment')
    target=next(r for r in m['rows'] if r['Command'].startswith('AssignFieldGuard|') and not r['IsDisabled'])
    assert 'Would cover '+expected+' observed contacts' in target['Hint'],target
    up_to(m,target)
    selected=call('world-actions',branch+'-forecast')
    assert selected['selected']==target['Display'],selected
    if branch=='cover': capture('01-causeway-forecast')
    preview=state(branch+'-before-assignment')
    assert preview['tick']==5610 and one(preview,'CampPumpIntake')['guard'] is None,preview
    keys('Enter')
    back_out()
    read('Y',branch,'Mire',expected,'braced pump intake',screenshot)
    final=state(branch+'-final')
    assert final['tick']==5620 and final['lastClaim']==-1,final
    pool=one(final,'MirePool',(14,17))
    brace=one(final,'CampPumpIntake',(14,18))
    frame=one(final,'CampGuard',frame_cell)
    assert pool['volume']==60 and pool['draw']==-1 and brace['guard']==frame['ID'] and brace['hp']==12 and frame['hp']==14 and brace['reserved'] is None and not brace['attacked'],(pool,brace,frame)
    if branch=='cover':
        keys('F5')
        time.sleep(.6)
        subprocess.run([sys.executable,'archive.py','CoverAssigned',prefix+'.json'],check=True,capture_output=True)
    stop()

def fresh():
    fork('fork-causeway-fresh',ROOT/'archives/CoverAssigned/receipt.json','Overworld.19.7.0')
    read('Y','fresh','Mire','3/5','braced pump intake')
    s=state('fresh-final')
    assert s['tick']==5620 and s['lastClaim']==-1
    assert one(s,'MirePool',(14,17))['volume']==60
    assert one(s,'CampPumpIntake')['guard']==one(s,'CampGuard',(14,20))['ID']
    stop()

def stump():
    fork('fork-stump',RECEIPTS['stump'],'Overworld.2.5.0')
    initial=state('stump-initial')
    assert initial['tick']==9080
    read('U','stump','Ground','3/8','camp box','04-stump-coverage')
    s=state('stump-final')
    assert s['tick']==9080 and not one(s,'CampBox',(45,13))['contents']
    assert one(s,'CampBox')['guard']==one(s,'CampGuard',(43,13))['ID']
    stop()

if __name__=='__main__':
    ready=call('compiled')
    assert ready['ready'] and not ready['compiling'] and not ready['playing'] and ready['privateRoot'] is None,ready
    modes=sys.argv[1:] or ['cover','exposed','fresh','stump']
    try:
        for mode in modes:
            if mode=='cover': causeway('cover','3/5','B',(14,20),'02-causeway-covered')
            elif mode=='exposed': causeway('exposed','2/5','RightArrow',(16,19),'03-causeway-exposed')
            elif mode=='fresh': fresh()
            elif mode=='stump': stump()
    finally:
        if call('runtime-ready')['owned']: stop()
