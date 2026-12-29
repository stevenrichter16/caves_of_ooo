import hashlib
import json
import shutil
from pathlib import Path
from xml.etree import ElementTree

run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
out=repo/'Docs/Verification/MachineSystems/CinderholdTorchDrying20261127'
results=run.parents[1]/'results'
identity='5af19e50c1904d1bae18f0978a67e61a'

def read(path): return json.loads(path.read_text())
def receipt(name): return read(run/f'{name}.json')['data']['result']
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()

def state(name):
    value=receipt(name)
    relevant=('too wet to light','conjure water','you dry','you light','sari-snake','bleed','sp.')
    return {**{k:value[k] for k in ('zone','x','y','tick','hp','sp','drams','objects')},
            'messages':[line for line in value['log'] if any(text in line.lower() for text in relevant)]}

archives={}
for label in ('TorchPublicFireStart','TorchTrialStarted','TorchLearnedWater','TorchWetGround','TorchWetAcquired',
              'TorchWetBesideFire','TorchDryBeforeLight','TorchRelitAfterDrying'):
    record=read(run/'archives'/label/'receipt.json'); directory=Path(record['archive']); meta=read(directory/'Quick.json')
    hashes={key:sha(directory/key) for key in record['files']}
    assert hashes==record['files'],label
    archives[label]={'tick':meta['Turn'],'zone':meta['ActiveZoneID'],'files':hashes}

def native_test(label):
    path=results/f'hearth-drying-preview-{label}-20261127.xml'
    it=ElementTree.parse(path).getroot()
    totals={key:int(it.attrib[key]) for key in ('total','passed','failed','skipped','inconclusive')}
    return {'totals':totals,'xmlSha256':sha(path),'failedCases':[case.attrib['name'] for case in it.findall('.//test-case[@result="Failed"]')]}

stages=('dry-torch-start','dry-torch-on-ground','dry-torch-out-on-ground','torch-wetted-by-cast','torch-wet-acquired',
        'torch-wet-beside-public-fire','torch-wet-light-refused','torch-wet-packed-at-fire',
        'torch-two-waits-control','torch-drying-result-1','torch-drying-result-2','torch-relit-after-drying','torch-relit-fresh-continue')
q={}
for i in (1,2):
    name=f'torch-drying-quote-{i}'
    candidates=list(run.glob(name+'*.json'))
    q[str(i)]=next(row for path in candidates for row in read(path)['data']['result']['rows'] if row['Command']=='DryGear|'+identity)
if (run/'torch-drying-result-3.json').is_file():
    stages=stages+('torch-drying-result-3',)
record={'baseRuntime': '2e98519f42372a0e6a6b5074ab4cf5061aadf080','baseMain':'cd2bf308c97f25582fbbdfad56805ff252eb958b',
        'seed':65,'stages':{name:state(name) for name in stages},'quotes':q,'nativeTests':{l:native_test(l) for l in ('red','green')},
        'archives':archives,'playModeClosed':receipt('torch-fresh-finish-environment'),'preservation':read(run/'guard-after.json'),
        'archiveRoot':str(run/'archives')}
out.mkdir(parents=True,exist_ok=True)
for filename in ('drying-01-wet-loose-torch','drying-02-wet-refusal','drying-03-torch-preview','drying-04-torch-preview','drying-05-same-torch-relit'):
    shutil.copyfile(run/'screens'/f'{filename}.png',out/f'{filename}.png')
(out/'observations.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n')
