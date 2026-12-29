import hashlib
import shutil
from play_helpers import *

d={(-1,0):'LeftArrow',(1,0):'RightArrow',(0,-1):'UpArrow',(0,1):'DownArrow',(-1,-1):'Y',(1,-1):'U',(-1,1):'B',(1,1):'N'}
def archive(label):
    fork=json.loads((ROOT/'fork-receipt.json').read_text())['data']['result']
    src=Path(fork['target'])
    target=ROOT/'archives'/label/src.name
    target.mkdir(parents=True,exist_ok=False)
    for file in src.glob('Quick.*'):
        shutil.copy2(file,target/file.name)
    return {str(file.relative_to(ROOT)):hashlib.sha256(file.read_bytes()).hexdigest() for file in target.glob('Quick.*')}

try:
    start=call('survey')
    report=call('town-approach')
    assert start['zone']=='Overworld.3.6.0' and (start['X'],start['Y']) == (0,22), start
    receipts=archive('TownArrival880')
    assert json.loads((ROOT / next(p for p in receipts if p.endswith('/Quick.json'))).read_text())['Turn']==880
    steps=next(v['ordinary'] for v in report['reports'] if v['target']=='Beyond the bridge')
    x,y=start['X'],start['Y']
    # Split after reaching the actual bridge so the read proves native footing.
    split=None
    for i, step in enumerate(steps):
        x+=step['dx']
        y+=step['dy']
        if 23<=x<=25 and y in (13,14):
            split=i+1
            break
    assert split, steps
    for index, batch in enumerate([steps[:split],steps[split:]]):
        for offset in range(0,len(batch),8):
            keys(*[d[(step['dx'],step['dy'])] for step in batch[offset:offset+8]])
            point=call('survey')
            assert point['zone']=='Overworld.3.6.0' and point['hp']>=32 and point['pack']==start['pack'], point
        save=call('survey', 'on-bridge' if index==0 else 'east-of-bridge')
        print({k:save[k] for k in ('zone','tick','X','Y','hp','pack')},flush=True)
    assert (save['X'],save['Y'])==(29,14), save
    keys('F5')
    time.sleep(1)
    receipts.update(archive('AcrossBridge'))
    (ROOT/'retained-pins.json').write_text(json.dumps(receipts,indent=2)+'\n')
finally:
    if call('runtime-ready')['owned']:
        call('stop','clean-stop')
        await_ready(lambda s:not s['playing'] and s['root'] is None,40)
    end=call('final-environment','after')
    assert json.loads((ROOT/'before.json').read_text())['data']['result']==end, end
    known=json.loads((ROOT/'source-pins.json').read_text())
    assert all(hashlib.sha256(Path(file).read_bytes()).hexdigest()==sha for file,sha in known.items())
