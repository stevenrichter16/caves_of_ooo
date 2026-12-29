import hashlib
import json
from pathlib import Path
import shutil
import xml.etree.ElementTree as E
run = Path(__file__).resolve().parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/MorrowfastBridgeFooting20261129')
read = lambda name: json.loads((run/(name+'.json')).read_text())['data']['result']
before, after = read('environment-before'), read('environment-after')
assert before == after and after['saveRoot'] is None and not after['playing'], (before, after)
floor_start, floor_end = read('baseline-on-deck'), read('intact-deck')
for key in ('tick','X','Y','hp','pool','volume','pack'):
    assert floor_start[key]==floor_end[key], key
assert floor_start['wet'] and not floor_end['wet'] and read('removed-fresh')==read('removed-blocked')
guards = json.loads((run/'guard-after.json').read_text())
assert not any(group['changed'] for group in guards.values()), guards
cargo_states = sorted(p.stem for p in run.glob('cargo-receipt-*.json'))
receipt = read(cargo_states[-1])
transit = read('cargo-turn-3')
assert read('cargo-fresh')==transit and receipt['stage']=='Delivered' and receipt['box']==transit['box']
assert receipt['clay']==transit['clay'] and receipt['escrow']==0 and receipt['workerMoney']==5
cases = ['baseline-before','baseline-on-deck','intact-bank','intact-deck','intact-east','bridge-menu',
         'removed','removed-blocked','removed-fresh','cargo-fixture','cargo-initial','cargo-offer','cargo-fresh']
cases.extend(sorted(p.stem for p in run.glob('cargo-turn-*.json')))
cases.extend(cargo_states)
files = ['01-intact-deck.png','02-loaded-porter.png','03-removed-crossing.png']
for image in files:
    shutil.copy2(run/'screens'/image,proof/image)
hashes = {name: hashlib.sha256((proof/name).read_bytes()).hexdigest() for name in files}
archives = {name: json.loads((run/'archives'/name/'receipt.json').read_text())['files'] for name in ['RemovedBridge','CargoAtBridge']}
def counts(name):
    report = E.parse(run/(name+'.xml')).getroot()
    return {key: int(report.get(key)) for key in ('total','passed','failed','skipped')}
data = {'checks':{name:counts(name) for name in ('red','final')},'saveArchives':archives,
    'normalSaveAndTrackedFileGuards':guards,'editorRestored':after,'screenshots':hashes,'world':{name:read(name) for name in cases}}
(proof/'observations.json').write_text(json.dumps(data,indent=2)+'\n')
