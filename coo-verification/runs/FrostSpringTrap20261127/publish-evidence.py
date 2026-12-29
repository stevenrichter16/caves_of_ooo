from pathlib import Path
import hashlib
import json
import re
import xml.etree.ElementTree as ET
run=Path(__file__).resolve().parent
base=run.parent.parent
names=('ledger-job-start','survey-read','ledger-reward-field','after-ledger-reward','trap-quote','trap-bought','bought-trap-ready','lichen-before-retreat','deep-lichen-retreated-gather','left-patchbearer','east-shelf-arrival','dry-target','dry-target-world-actions','paired-fresh','poured-water','immediate-freeze','direct-fresh','packed-loaded','trap-branch-poured','cold-trap-place-menu','armed-over-water','armed-fresh','sprung-on-step','spent-fresh','new-spring-trap-guide','reader-no-time','restored-editor','final-reader-editor')
def read(name):
    return json.loads((run/(name+'.json')).read_text())['data']['result']
saved={}
for label in ('BoughtTrap','LichenOnAtlas','ShoulderBefore','DirectIce','ArmedWater','SpentWater'):
    files=list((base/'checkpoints'/run.name/label).glob('*/Quick.*'))
    assert len(files)==4,label
    saved[label]={'folder':str(files[0].parent),'metadata':json.loads(next(f for f in files if f.name=='Quick.json').read_text()),'sha256':{f.name:hashlib.sha256(f.read_bytes()).hexdigest() for f in sorted(files)}}
def result(name):
    path=base/'results'/name
    xml=ET.parse(path.with_suffix('.xml')).getroot()
    return {'results':str(path.with_suffix('.xml')), 'counts':{k:int(xml.get(k) or 0) for k in ('total','passed','failed','inconclusive','skipped')}, 'compilerErrors':len(re.findall(r'error CS[0-9]+',path.with_suffix('.log').read_text(errors='replace')))}
data={
'scope':'Native Flat Editor, normal seed65 acquisition and step actions; patched guide confirmed after the same gameplay. Matched branches fork at ShoulderBefore. The water coating value 2147483647 is a duration sentinel, while each physical puddle volume is one.',
'play':{name:read(name) for name in names},'checkpoints':saved,
'native':{key:result('frost-trap-reader-'+key+'-20261127') for key in ('red','green')},
'preservation':json.loads((run/'guard-after.json').read_text())}
target=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/FrostSpringTrap20261127/observations.json')
target.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
