from pathlib import Path
from xml.etree import ElementTree
import hashlib
import json
import shutil

base=Path('/Users/steven/coo-verification')
run=base/'runs/GasSourceContinue20261127'
root=Path('/Users/steven/caves-of-ooo')
out=root/'Docs/Verification/MachineSystems/GasSourceContinue20261127'

def read(name):
    return json.loads((run/f'{name}.json').read_text())['data']['result']

def sha(path):
    with path.open('rb') as data:
        return hashlib.file_digest(data,'sha256').hexdigest()

native={}
for phase in ('red','green'):
    xml=base/'results'/f'gas-source-continue-{phase}-20261127.xml'
    raw=ElementTree.parse(xml).getroot()
    counts={label:int(raw.attrib[label]) for label in ('passed','failed','skipped','inconclusive','total')}
    cases={case.attrib['name']:case.attrib['result'] for case in raw.iter('test-case') if 'AfterCrossZoneContinue' in case.attrib['name']}
    log=xml.with_suffix('.log')
    errors=sum('error CS' in line for line in log.read_text(errors='replace').splitlines())
    native[phase]={'counts':counts,'addedCases':cases,'compilerErrors':errors,'logSha256':sha(log),'xmlSha256':sha(xml)}
    assert len(cases)==2 and errors==0
assert native['red']['counts']['failed']==1 and native['green']['counts']['passed']==250

live={}
for name in ('brine','approach','mire-torch-selected','ignition','on-shore','exposed','outside','outside-identity','fresh-continued','fresh-identity','fresh-wait','apply-continued','apply-after-reload','legacy-continued','short-fresh-identity','short-fresh-wait'):
    raw=read(name)
    if 'items' in raw:
        raw['items']=[item for item in raw['items'] if item['id']=='11384' or item['creator']=='11384']
    if 'log' in raw:
        raw['log']=[line for line in raw['log'] if not line.startswith('ÍÍ')][-7:]
    live[name]=raw
assert live['outside-identity']==live['fresh-identity']
assert live['fresh-wait']['hp']==live['fresh-continued']['hp']-2
assert live['apply-after-reload']['hp']==live['apply-continued']['hp']
assert live['apply-after-reload']['gas'] is None and live['apply-after-reload']['pad']==[]
assert live['legacy-continued']['gas']['source'] is None

archives={}
for name,folder in (
    ('startingBrine',base/'checkpoints/SumpsieveGasPad20261127/BrineArrival7070'),
    ('preFixPoisoned',base/'checkpoints/SumpsieveGasPad20261127/Poisoned7160'),
    ('newLongPoisoned',base/'checkpoints/GasSourceContinue20261127/LongPoisoned7160'),
    ('newShortPoisoned',base/'checkpoints/GasSourceContinue20261127/Poisoned7160'),
):
    archives[name]={path.name:sha(path) for path in sorted(folder.rglob('Quick.*'))}
    assert len(archives[name])==4

screens={}
for path in sorted((run/'screens').glob('*.png')):
    shutil.copyfile(path,out/path.name)
    screens[path.name]=sha(out/path.name)
assert len(screens)==3

source_files=(
    'Assets/Scripts/Gameplay/Effects/Concrete/PoisonedByGasEffect.cs',
    'Assets/Scripts/Gameplay/Materials/GasPoisonPart.cs',
    'Assets/Tests/EditMode/Gameplay/Materials/GasPoisonPartTests.cs',
)
record={'baseline':'4eb878f0fd682ddf7056e79eddc6a469a9dacd85',
        'candidateSha256':{name:sha(root/name) for name in source_files},
        'native':native,'live':live,'saveArchiveSha256':archives,'screenshots':screens,
        'editorAtExit':read('environment-after'),
        'protectedHashesMatched':{'priorTrackedFiles':87,'normalQuickSaveFiles':876}}
(out/'observations.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n')
