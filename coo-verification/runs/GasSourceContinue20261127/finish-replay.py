from play_helpers import *
import shutil

start_record=json.loads((ROOT/'start-brine-receipt.json').read_text())['data']['result']
exposed=expect('exposed',zone='Overworld.15.8.0',x=44,y=12,tick=7150)
assert exposed['gas']['source']=='11384' and exposed['gas']['Duration']>1,exposed['gas']
call('capture-exposure')
keys('LeftShift+Comma')
pre=expect('outside',zone='WorldMap',x=45,y=11,tick=7160)
assert pre['gas']['source']=='11384' and pre['gas']['Duration']==exposed['gas']['Duration']-1 and pre['hp']>2
identity=call('source-identity','outside-identity')
assert identity['sameMire'] and identity['samePatient'],identity
keys('F5')
checkpoint=Path('/Users/steven/coo-verification/checkpoints/GasSourceContinue20261127/Poisoned7160')/Path(start_record['target']).name
checkpoint.mkdir(parents=True, exist_ok=False)
for path in Path(start_record['target']).glob('Quick.*'):
    shutil.copy2(path,checkpoint/path.name)
assert len(list(checkpoint.iterdir()))==4
call('stop','replay-cleanup')
