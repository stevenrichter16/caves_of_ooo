from pathlib import Path
from xml.etree import ElementTree
import hashlib
import json
import shutil

base=Path('/Users/steven/coo-verification')
run=base/'runs/CutbankRaisedBanks20261127'
out=Path('Docs/Verification/MachineSystems/CutbankRouteReaders20261127')

def read(name):
    return json.loads((run/f'{name}.json').read_text())['data']['result']

def digest(path):
    with path.open('rb') as data:
        return hashlib.file_digest(data,'sha256').hexdigest()

stages={name:read(name) for name in ('notice-examine','unmodified-saved-prose','updated-notice','updated-post','after-read-prose','reader-environment')}
for key in ('notice','post'):
    assert stages['unmodified-saved-prose'][key]==stages['after-read-prose'][key]
assert stages['updated-notice']['owner']==stages['unmodified-saved-prose']['notice']['ID']
assert stages['updated-post']['owner']==stages['unmodified-saved-prose']['post']['ID']

native={}
for phase in ('red','green'):
    xml=base/'results'/f'cutbank-reader-{phase}-20261127.xml'
    tree=ElementTree.parse(xml).getroot()
    counts={key:int(tree.attrib[key]) for key in ('total','passed','failed','skipped','inconclusive')}
    log=xml.with_suffix('.log')
    errors=sum('error CS' in line for line in log.read_text(errors='replace').splitlines())
    named={entry.attrib['name']:entry.attrib['result'] for entry in tree.iter('test-case') if entry.attrib['name'].startswith('Cutbank')}
    native[phase]={'counts':counts,'focusedCases':named,'compilerErrors':errors,'logSha256':digest(log),'xmlSha256':digest(xml)}
    assert len(named)==5 and errors==0
assert native['red']['counts']['failed']==2 and native['green']['counts']['passed']==172

images={}
for image in sorted((run/'reader-screens').glob('*.png')):
    shutil.copyfile(image,out/image.name)
    images[image.name]=digest(out/image.name)
assert len(images)==2

readouts=base/'checkpoints/CutbankRaisedBanks20261127/WestFork'
files={p.name:digest(p) for p in sorted(readouts.rglob('Quick.*'))}
assert len(files)==4
protected=json.loads((base/'runs/BedReservationLoad20261127/protected-before.json').read_text())
for group in ('foreign','saves'):
    assert all(digest(Path(name))==old for name,old in protected[group].items()),group
    print(group,len(protected[group]))
record={'baseline':'6dcc5a367091437f32f5a0a52a95fd7e081b0af8','native':native,'live':stages,'westForkArchiveSha256':files,'screenshots':images,'normalQuickSaveFilesPreserved':876,'priorTrackedFilesPreserved':87}
(out/'observations.json').write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n')
