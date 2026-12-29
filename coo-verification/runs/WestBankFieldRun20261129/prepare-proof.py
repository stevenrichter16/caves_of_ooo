from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/WestBankFieldRun20261129')
proof.mkdir(parents=True, exist_ok=True)

def record(name):
    return json.loads((run / (name + '.json')).read_text())

def snapshot(name):
    return record(name)['data']['result']

states = {name: snapshot(name) for name in (
    '00-town-start', '01-first-field', '02-field-approach', '03-booked', '04-source-ready',
    '05-source-ready-continue', '06-crossed', '07-crossing-continue', '08-paid',
    '09-paid-continue', '10-block-ready', '11-blocked', '12-blocked-continue'
)}
initial = states['04-source-ready']
assert initial == states['05-source-ready-continue'] == states['10-block-ready']
assert states['06-crossed']['pending'] == states['07-crossing-continue']['pending'] == initial['pending']
assert states['08-paid']['received']['id'] == states['09-paid-continue']['received']['id'] == initial['pending']['id']
assert states['08-paid']['purse'] == states['09-paid-continue']['purse'] == 58
assert states['11-blocked']['pending'] == states['12-blocked-continue']['pending'] == initial['pending']
assert not states['11-blocked']['registration'] and not states['12-blocked-continue']['registration']
assert states['11-blocked']['purse'] == states['12-blocked-continue']['purse'] == 50

observations = {
    'entryPoint': 'Unity 6000.3.4f1, GameBootstrap with normal keyboard inputs',
    'seed': 65,
    'startingCheckpoint': 'RouteJournal20261129/NamedWestBankRoute, earned produce',
    'states': states,
    'interactionMenus': {name: snapshot(name) for name in ('02-book-menu','08-paid-menu')},
    'controlledLandingBlocker': snapshot('control-block'),
    'archivePins': {label: json.loads((run / 'archives' / label / 'receipt.json').read_text())['files']
                 for label in ('SourceReady','TownArrival','Paid','BlockedArrival')},
    'guard': record('guard-after'),
    'editorBefore': snapshot('all-environment-before'),
    'editorAfter': snapshot('all-environment-after'),
}
assert observations['editorBefore'] == observations['editorAfter']
assert not any(v['changed'] for v in observations['guard'].values())

for name, original in [('baseline', 'red'), ('verified', 'final')]:
    data = (run / f'{original}.xml').read_bytes()
    (proof / f'native-{name}.xml.gz').write_bytes(gzip.compress(data, mtime=0))
    result = ET.fromstring(data)
    observations[name + 'Tests'] = {key: int(result.attrib[key]) for key in ('passed','failed','skipped')}

for screen in sorted((run / 'screens').glob('0*.png')):
    shutil.copyfile(screen, proof / screen.name)
observations['screenshotSHA256'] = {
    p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(proof.glob('*.png'))
}
(proof / 'observations.json').write_text(json.dumps(observations, ensure_ascii=False, indent=2) + '\n')
print(observations['verifiedTests'], observations['guard'])
