from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/WestBankSavedWalk20261129')
proof.mkdir(parents=True, exist_ok=True)

def record(name):
    return json.loads((run / (name + '.json')).read_text())

def snapshot(name):
    return record(name)['data']['result']

states = {name: snapshot(name) for name in (
    '03-booked','04-source-ready','05-source-ready-continue','06-crossed',
    '07-crossing-continue','detour-save','detour-continue','08-paid',
    '09-paid-continue','10-block-ready','11-blocked','12-blocked-continue'
)}
assert states['03-booked']['BookedWalk']['Name']=='west bank'
assert states['04-source-ready']==states['05-source-ready-continue']==states['10-block-ready']
assert states['detour-save']==states['detour-continue']
assert states['08-paid']==states['09-paid-continue']
assert states['08-paid']['received']['id']==states['03-booked']['pending']['id']
assert states['08-paid']['purse']==58 and states['08-paid']['Budget']==0
assert states['11-blocked']['pending']==states['12-blocked-continue']['pending']==states['03-booked']['pending']
assert states['11-blocked']['purse']==states['12-blocked-continue']['purse']==50

observations = {
    'entryPoint': 'Unity 6000.3.4f1, GameBootstrap with normal keyboard inputs',
    'seed': 65,
    'startingCheckpoint': 'RouteJournal20261129/NamedWestBankRoute, earned produce and saved walk',
    'states': states,
    'requiredVisit': record('required-visit'),
    'detourAndRejoin': record('mira-detour'),
    'interactionMenus': {name: snapshot(name) for name in ('02-book-menu','08-paid-menu')},
    'controlledLandingBlocker': snapshot('control-block'),
    'archivePins': {label: json.loads((run / 'archives' / label / 'receipt.json').read_text())['files']
                 for label in ('SourceReady','TownArrival','Detour','Paid','BlockedArrival')},
    'guard': record('guard-after'),
    'editorBefore': snapshot('all-environment-before'),
    'editorAfter': snapshot('all-environment-after'),
}
assert observations['editorBefore'] == observations['editorAfter']
assert not any(v['changed'] for v in observations['guard'].values())
assert observations['requiredVisit']['cx']==71 and observations['requiredVisit']['cy']==12

for name, original in [('baseline', 'red'), ('verified', 'final')]:
    data = (run / f'{original}.xml').read_bytes()
    (proof / f'native-{name}.xml.gz').write_bytes(gzip.compress(data, mtime=0))
    result = ET.fromstring(data)
    observations[name + 'Tests'] = {key: int(result.attrib[key]) for key in ('passed','failed','skipped')}

for name in ('source-walk-trace.jsonl','town-walk-trace.jsonl'):
    (proof / (name+'.gz')).write_bytes(gzip.compress((run / name).read_bytes(),mtime=0))
for screen in sorted((run / 'screens').glob('0*.png')):
    shutil.copyfile(screen, proof / screen.name)
observations['screenshotSHA256'] = {
    p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(proof.glob('*.png'))
}
(proof / 'observations.json').write_text(json.dumps(observations, ensure_ascii=False, indent=2) + '\n')
print(observations['verifiedTests'], observations['guard'])
