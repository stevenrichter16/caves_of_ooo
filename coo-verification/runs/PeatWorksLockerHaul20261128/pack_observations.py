import hashlib,json,shutil,sys,xml.etree.ElementTree as E
from pathlib import Path
run=Path(__file__).resolve().parent
out=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PeatWorksLockerHaul20261128')
def receipt(name):
    return json.loads((run/(name+'.json')).read_text())['data']['result']
def counts(file):
    node=E.parse(run/file).getroot()
    return {k:int(node.get(k)) for k in ('total','passed','failed','skipped','inconclusive')}
def sha(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()
def archive(label):
    a=json.loads((run/'archives'/label/'receipt.json').read_text())
    root=Path(a['archive'])
    assert all(sha(root/n)==h for n,h in a['files'].items())
    return dict(label=label,archive=a['archive'],files=a['files'])
names=('old-beside','old-apron-taken','old-moved-in-hand','old-released',
       'new-beside','new-apron-taken','new-moved-in-hand','new-released','new-apron-worn','fresh-locker')
states={name:receipt(name) for name in names}
for phase in ('beside','apron-taken','moved-in-hand','released'):
    a,b=(states[p+'-'+phase] for p in ('old','new'))
    assert all(a[k]==b[k] for k in a if k!='log'),phase
fields=('zone','x','y','lx','ly','tick','hp','speed','strength','actor','acidResistance','weight','grip','penalty','items','carried','worn')
for k in fields:
    a,b=(states[n][k] for n in ('new-apron-worn','fresh-locker'))
    if k in ('items','carried','worn'): a,b=sorted(a,key=lambda e:e['ID']),sorted(b,key=lambda e:e['ID'])
    assert a==b,k
guard=json.loads((run/'guard-after.json').read_text())
assert all(not g['changed'] for g in guard.values())
editor=receipt('final-editor')
assert not editor['playing'] and editor['saveRoot'] is None and not editor['ownedKeyboard'],editor
source=json.loads((run/'source-pin.json').read_text())
assert all(sha(Path(source['checkpoint'])/name)==h for name,h in source['sha'].items())
for filename,dest in {'01-loaded.png':'loaded.png','02-lighter.png':'lighter.png','03-moved.png':'moved.png'}.items():
    shutil.copy2(run/'screens'/filename,out/dest)
tests={f:counts(f) for f in ('red.xml','green.xml')}
assert tests['green.xml']['passed']==246 and tests['green.xml']['failed']==0
evidence={
    'baseline':sys.argv[1], 'seed':65,'sourceSave':source,
    'readers':{n:receipt(n) for n in ('old-loaded-reader','new-loaded-reader','new-lighter-reader','new-moved-reader','fresh-reader')},
    'loot':receipt('new-loot-before'),
    'state':states,
    'saveFiles':[archive(k) for k in ('OldLockerPulled','NewLockerPulled')],
    'freshComparedFields':list(fields),
    'tests':tests,
    'preservation':{'files':guard,'preferences':json.loads((run/'preference-restoration.json').read_text()),'editor':editor},
    'scope':'Unity Editor on Apple M5. Standard Continue and movement, withdrawal, hauling and equip inputs. Acid resistance was recorded at equip and fresh Continue, without an acid exposure.'
}
(out/'observations.json').write_text(json.dumps(evidence,indent=2,ensure_ascii=False)+'\n')
