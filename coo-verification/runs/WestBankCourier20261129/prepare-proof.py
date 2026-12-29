from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/WestBankCourier20261129')
proof.mkdir(parents=True, exist_ok=True)

def read(name):
    return json.loads((run / (name + '.json')).read_text())

def snapshot(name):
    return read(name)['data']['result']

observations = {
    'entryPoint': 'Unity 6000.3.4f1, GameBootstrap with native keyboard actions',
    'seed': 65,
    'startingCheckpoint': 'RouteJournal20261129/NamedWestBankRoute',
    'states': {name: snapshot(name) for name in (
        'delivery-start', 'delivery-booked', '02-blocked', '03-blocked-fresh',
        '04-delivered', '05-paid-fresh', '06-paid-recheck', 'reclaim-booked', 'reclaim-returned'
    )},
    'interactionMenus': {name: snapshot(name) for name in (
        'delivery-offer', '02-blocked-counter-menu', '04-filled-counter-menu', 'reclaim-offer'
    )},
    'savePins': {label: json.loads((run / 'archives' / label / 'receipt.json').read_text())['files']
                 for label in ('BlockedDispatch','PaidDispatch')},
    'guard': read('guard-after'),
    'editorBefore': snapshot('environment-before'),
    'editorAfter': snapshot('environment-after'),
}
states = observations['states']
assert states['02-blocked'] == states['03-blocked-fresh']
assert states['04-delivered'] == states['05-paid-fresh']
assert states['05-paid-fresh']['stock'] == states['06-paid-recheck']['stock']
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
