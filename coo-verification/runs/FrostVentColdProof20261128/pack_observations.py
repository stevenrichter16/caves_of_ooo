import hashlib,json,shutil,sys,xml.etree.ElementTree as ET
from pathlib import Path
r=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
out=repo/'Docs/Verification/MachineSystems/FrostVentColdProof20261128'
def receipt(name):
    return json.loads((r/(name+'.json')).read_text())['data']['result']
def counts(file):
    node=ET.parse(r/file).getroot()
    return {k:int(node.get(k)) for k in ('total','passed','failed','skipped','inconclusive')}
def sha(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()
def save(label):
    a=json.loads((r/'archives'/label/'receipt.json').read_text())
    root=Path(a['archive'])
    assert all(sha(root/n)==h for n,h in a['files'].items())
    return dict(label=label,archive=a['archive'],files=a['files'])
def use_state(name):
    d=receipt(name)
    return {k:d[k] for k in ('zone','x','y','tick','hp','coldResistance','freeze','thaw','moisture','cellCold','layers','footing','nearVents','pack','worn') if k in d}
fields=('zone','x','y','tick','hp','coldResistance','freeze','thaw','moisture','pack','worn','cellCold','layers','footing','nearVents')
state={k:use_state(k) for k in ('before-emptying-brine','after-emptying-brine','after-pressing-lichen','bare-start','bare-after-pour','coated-start','coated-after-pour','dry-after-pour','updated-start','updated-after-pour','fresh-updated-frozen')}
assert state['bare-after-pour']['thaw']==8 and state['coated-after-pour']['thaw']==5 and state['updated-after-pour']['thaw']==5
assert all(state['fresh-updated-frozen'][k]==state['updated-after-pour'][k] for k in fields)
guard=json.loads((r/'guard-after.json').read_text())
assert all(not data['changed'] for data in guard.values())
editor=receipt('frost-final-editor')
assert not editor['playing'] and editor['saveRoot'] is None and not editor['ownedKeyboard'],editor
source=json.loads((r/'source-pin.json').read_text())
assert all(sha(Path(source['checkpoint'])/name)==h for name,h in source['sha'].items())
for name in ('01-updated-vent-reader.png','02-bare-frozen.png','02-updated-frozen.png'):
    dest={'01-updated-vent-reader.png':'vent-examine.png','02-bare-frozen.png':'plain-freeze.png','02-updated-frozen.png':'coated-freeze.png'}[name]
    shutil.copy2(r/'screens'/name,out/dest)
result={
    'baseline':sys.argv[1], 'seed':65,
    'sourceSave':source,
    'route':{k:receipt(k) for k in ('d1-crate-provenance','d1-crate-after','cave-bear-road-interruption','d3-east-vent')},
    'oldReader':receipt('bare-vent-reader'),
    'updatedReader':receipt('updated-vent-reader'),
    'state':state,
    'saveFiles':[save(k) for k in ('EarnedLichen','PressedLichen','ReadyAtEastVent','BareFrozen','CoatedFrozen','UpdatedFrozen')],
    'freshComparedFields':list(fields),
    'tests':{k:counts(k) for k in ('red.xml','red-corrected.xml','green.xml')},
    'preservation':{'files':guard,'preferences':json.loads((r/'preference-restoration.json').read_text()),'editor':editor},
    'scope':'Unity Editor on Apple M5. No supplied objects, forced climate, manual world edits or new standalone package. Native read-only instrumentation records the same normal player actions.'
}
(out/'observations.json').write_text(json.dumps(result,indent=2,ensure_ascii=False)+'\n')
