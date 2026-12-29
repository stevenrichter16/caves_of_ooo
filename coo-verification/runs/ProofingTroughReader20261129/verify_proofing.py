import hashlib
import shutil
from caravan_helpers import back_out
from caravan_media import snap
from play_helpers import *
from start import start
from wild import stop
from work import aims, choose, pack_action, work

ZONE='Overworld.10.11.0'
TROUGH='2133'
CAP='19e161d0e4094b16b6746d8cd360cf38'
FLASK='2236'
LICHEN='2175'
CLAY='2243'
PROOF='ProofGarment|'+CAP+'|cold'

def section(record,heading):
    return next(s for s in record['sections'] if s['Heading']==heading)

def item(data,id):
    return next(i for i in data['pack'] if i['ID']==id)

def examine(label,ready,capture=None):
    initial=call('proofing-state',label+'-before')
    menu=aims(work(39,10),TROUGH,lambda row:row['Command']==PROOF or row['DisabledCode']=='no-proofing')
    assert menu['target']==TROUGH,menu
    assert any(r['Command'].startswith('TakeUp|') for r in menu['rows']),menu
    row=next(r for r in menu['rows'] if r['Command']==PROOF or r['DisabledCode']=='no-proofing')
    assert row['IsDisabled']!=ready,row
    call('world-actions',label+'-menu')
    keys('X')
    photo=call('read-ui',label+'-overview')
    assert photo['open'] and photo['subject']==TROUGH,photo
    how=section(photo,'How to use')['Text']
    assert all(s in how for s in ('Choose a garment and an element','4 units of one kind','2 fire clay','+25 resistance while worn')),how
    assert 'could be proofed' not in str(photo),photo
    assert 'Right now you can: proof a garment' in how if ready else 'choose Press into a flask' in how,how
    lines=' '.join(photo['lines'])
    assert all(s in lines for s in ('4 units of one kind','2 fire clay','+25 resistance while worn')),photo
    if capture:
        snap(capture)
    keys('Tab')
    detail=call('read-ui',label+'-details')
    notes=section(detail,'Use notes')
    assert notes['DetailsOnly'] and section(detail,'Description')['DetailsOnly'],detail
    assert all(s in notes['Text'] for s in ('temporary coat','get no materials back','choose Press into a flask'))
    if label=='missing':
        for _ in range(detail['count']):
            if 'get no materials back' in ' '.join(detail['lines']):
                snap('02-trough-details')
                break
            keys('RightArrow')
            detail=call('read-ui')
        else:
            raise AssertionError(detail)
    keys('Escape')
    assert photo==call('read-ui',label+'-restored')
    back_out()
    assert initial==call('proofing-state',label+'-after'),initial
    return initial

def press_twice():
    for i in range(2):
        before=call('proofing-state')
        assert item(before,LICHEN)['count']==7-i and item(before,FLASK)['volume']==2*i,before
        pack_action(LICHEN,'PressProofing|cold|'+FLASK,'press-'+str(i+1)+'-options')
        after=call('proofing-state','press-'+str(i+1)+'-outcome')
        assert after['tick']==before['tick']+10,after
        assert item(after,LICHEN)['count']==6-i and item(after,FLASK)['volume']==2*(i+1),after
        assert item(after,FLASK)['liquid']=='cold-proofing',after

def archive():
    keys('F5')
    root=Path(json.loads((ROOT/'workshop-fork.json').read_text())['data']['result']['target'])
    meta=root/'Quick.json'
    for _ in range(24):
        try:
            if json.loads(meta.read_text())['Turn']==2370:
                break
        except (OSError,ValueError):
            pass
        time.sleep(.25)
    else:
        raise AssertionError('private F5 did not reach 2370')
    dest=ROOT/'archives'/'Proofed2370'/root.name
    dest.mkdir(parents=True,exist_ok=True)
    files={}
    for f in root.glob('Quick.*'):
        shutil.copy2(f,dest/f.name)
        files[f.name]=hashlib.sha256(f.read_bytes()).hexdigest()
    assert len(files)==4,files
    (ROOT/'proofed-archive.json').write_text(json.dumps({'path':str(dest),'files':files},indent=2)+'\n')
    (ROOT/'fork-proofed.cs').write_text((ROOT/'fork-workshop.cs').read_text().replace(
        str(json.loads((ROOT/'workshop-fork.json').read_text())['data']['result']['checkpoint']),str(dest)))

def treatment():
    start('fork-workshop','workshop-fork',ZONE)
    old=examine('missing',False,'01-trough-first-read')
    assert old['position']==[40,9] and old['hp']==343 and old['maxHp']==400 and old['tick']==2340,old
    assert item(old,FLASK)['volume']==0 and item(old,CLAY)['count']==26 and old['proof'] is None,old
    press_twice()
    ready=examine('ready',True,'03-trough-ready')
    assert ready['tick']==2360 and item(ready,FLASK)['volume']==4 and item(ready,CLAY)['count']==26,ready
    menu=aims(work(39,10),TROUGH,PROOF)
    offered=choose(menu,PROOF,'04-proof-the-worn-cap')
    assert offered['IsDisabled'] is False and 'cold' in offered['Display'] and 'resistance' in offered['Hint'],offered
    back_out()
    result=call('proofing-state','proofed-state')
    assert result['tick']==2370 and result['cap']==CAP and result['proof']=={'Kind':'cold','Amount':25},result
    assert result['cold']==ready['cold']+25 and item(result,FLASK)['volume']==0 and item(result,CLAY)['count']==24,result
    archive()
    print('Exact cap proofed at 2370. Cold resistance',ready['cold'],'to',result['cold'],flush=True)

def reload():
    start('fork-proofed','proofed-fresh-fork',ZONE)
    after=call('proofing-state','proofed-fresh-continue')
    before=json.loads((ROOT/'proofed-state.json').read_text())['data']['result']
    assert after==before,(before,after)
    print('Fresh Continue retained exact paid equipment, liquids and clay.',flush=True)

if __name__=='__main__':
    stages=sys.argv[1:] or ['treatment','reload']
    for stage in stages:
        try:
            globals()[stage]()
        finally:
            stop()
