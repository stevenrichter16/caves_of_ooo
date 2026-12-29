import hashlib,json,shutil,sys,xml.etree.ElementTree as ET
from pathlib import Path
r=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
out=repo/'Docs/Verification/MachineSystems/GinmereRopeReadout20261128'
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
state_files=('upper-retained-start','lower-first-visit','cord-ordinary-payment','old-upper-adjacent','old-rigged',
    'old-rope-descended','old-rope-climbed','unvisited-before-reading','unvisited-after-refusal','short-before-reading','short-after-refusal',
    'new-upper-adjacent','new-rigged','new-rope-descended','new-rope-climbed','fresh-round-trip','fresh-descended','fresh-climbed')
states={n:receipt(n) for n in state_files}
fields=('zone','x','y','tick','hp','drams','cord','anchors','stairs')
for branch in ('unvisited','short'):
    for k in fields: assert states[branch+'-before-reading'][k]==states[branch+'-after-refusal'][k]
for k in fields:
    a,b=states['new-rope-climbed'][k],states['fresh-round-trip'][k]
    if k=='stairs': a,b=sorted(a,key=lambda row:row['ID']),sorted(b,key=lambda row:row['ID'])
    assert a==b,(k,a,b)
assert states['fresh-climbed']['cord']==states['fresh-round-trip']['cord']
guard=json.loads((r/'guard-after.json').read_text())
assert all(not data['changed'] for data in guard.values())
editor=receipt('final-editor')
assert not editor['playing'] and editor['saveRoot'] is None and not editor['ownedKeyboard'],editor
source=json.loads((r/'source-pin.json').read_text())
assert all(sha(Path(source['checkpoint'])/name)==h for name,h in source['sha'].items())
screens={'01-short-of-cord.png':'missing-cord.png','new-ready.png':'ready.png','03-descend.png':'descend.png','04-climb.png':'climb.png'}
for original,filename in screens.items():shutil.copy2(r/'screens'/original,out/filename)
result={
    'baseline':sys.argv[1], 'seed':704860946,'sourceSave':source,
    'menus':{n:receipt(n) for n in ('upper-unvisited-reader-menu','lower-no-cord-reader-menu','unvisited-popup','unvisited-popup-anchor','short-popup','short-popup-anchor','new-rig-menu','new-rig-target') if (r/(n+'.json')).is_file()},
    'readers':{n:receipt(n) for n in ('lower-no-cord-reader','old-upper-installed','old-lower-installed','unvisited-examined','short-examined','new-ready-reader','new-upper-installed','new-lower-installed')},
    'purchasedStock':receipt('orrit-at-contact'),
    'storeQuote':receipt('cord-purchase-quote'),
    'state':states,
    'freshStairComparison':'Exact owner, blueprint and coordinates matched by ID. The native index can enumerate the inserted rope in a different order after load.',
    'saveFiles':[save(k) for k in ('UpperUnvisited','LowerBothEndsNoCord','PurchasedCord','ReadyWithCord','OldRopeRoundTrip','NewRopeRoundTrip')],
    'tests':{k:counts(k) for k in ('red.xml','green.xml','final-green.xml')},
    'preservation':{'files':guard,'preferences':json.loads((r/'preference-restoration.json').read_text()),'editor':editor},
    'scope':'Unity Editor on Apple M5. Standard GameBootstrap Continue and ordinary movement, trade and world action inputs. No material supplied or position, weather, time or actor state edited.'
}
(out/'observations.json').write_text(json.dumps(result,indent=2,ensure_ascii=False)+'\n')
