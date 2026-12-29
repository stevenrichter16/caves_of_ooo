from play_helpers import *
import shutil

start_record=json.loads((ROOT/'start-brine-receipt.json').read_text())['data']['result']
expect('brine',zone='Overworld.15.8.0',x=40,y=12,tick=7070,hp=33)
for _ in range(3):
    keys('RightArrow')
expect('approach',zone='Overworld.15.8.0',x=43,y=12,tick=7100,hp=33)
keys('C')
keys('RightArrow')
initial=call('world-actions','mire-menu')
assert initial['mode']=='WorldActionMenuOpen',initial
assert any('11384' in entry['Command'] for entry in initial['rows']),initial
for _ in range(3):
    keys('DownArrow')
selected=call('world-actions','mire-torch-selected')
assert selected['selected']=='touch lit torch — mire [44,12]',selected
keys('Enter')
expect('ignition',zone='Overworld.15.8.0',x=43,y=12,tick=7110,hp=33)
for _ in range(3):
    keys('Period')
cloud=expect('on-shore',zone='Overworld.15.8.0',x=43,y=12,tick=7140)
assert any(o['gasId']=='marsh-gas' and o['x']==44 and o['y']==12 and o['creator']=='11384' for o in cloud['items']),cloud['items']
keys('RightArrow')
exposed=expect('exposed',zone='Overworld.15.8.0',x=44,y=12,tick=7150)
assert exposed['gas']['source']=='11384' and exposed['gas']['Duration']==10,exposed['gas']
call('capture-exposure')
keys('LeftShift+Comma')
pre=expect('outside',zone='WorldMap',x=45,y=11,tick=7160,hp=11)
assert pre['gas']['source']=='11384' and pre['gas']['Duration']==9
identity=call('source-identity','outside-identity')
assert identity['sameMire'] and identity['samePatient'],identity
keys('F5')
checkpoint=Path('/Users/steven/coo-verification/checkpoints/GasSourceContinue20261127/Poisoned7160')/Path(start_record['target']).name
checkpoint.mkdir(parents=True, exist_ok=False)
for path in Path(start_record['target']).glob('Quick.*'):
    shutil.copy2(path,checkpoint/path.name)
assert len(list(checkpoint.iterdir()))==4
call('stop','replay-cleanup')
