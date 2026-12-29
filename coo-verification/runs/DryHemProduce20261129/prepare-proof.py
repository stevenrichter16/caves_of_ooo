from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/DryHemProduce20261129')
proof.mkdir(parents=True, exist_ok=True)


def record(name):
    return json.loads((run / (name + '.json')).read_text())


def snapshot(name):
    return record(name)['data']['result']


states = {name: snapshot(name) for name in (
    '00-paid-start', '02-waiting-raw', '03-held-continue', '04-doorstep',
    '05-inside', '06-roasted', '07-serving-continue', '08-taken', '09-eaten', '10-eaten-continue'
)}
paid, held, cooked, taken, eaten = (states[name] for name in (
    '00-paid-start', '02-waiting-raw', '06-roasted', '08-taken', '09-eaten'
))
assert held == states['03-held-continue']
assert cooked == states['07-serving-continue']
assert eaten == states['10-eaten-continue']
assert paid['received']['id'] == held['received']['id'] == cooked['received']['id']
assert held['received']['owner'] == held['nell']['id'] and held['nell']['pack'] == [held['received']]
assert not held['DoorOpen'] and not held['stoveStock'] and not held['counterStock']
assert cooked['received']['count'] == 0 and cooked['received']['owner'] is None
assert cooked['KitchenDish']['id'] == taken['KitchenDish']['id']
assert cooked['stoveStock'] == [cooked['KitchenDish']] and taken['KitchenDish']['owner'] == taken['player']
assert not taken['stoveStock'] and not eaten['stoveStock']
assert all(state['purse'] == 58 and state['farraMarkers'] == paid['farraMarkers'] for state in states.values())
assert eaten['hp'] > taken['hp'] and eaten['ColdResistance'] - taken['ColdResistance'] == 20
assert not any(item['id'] == taken['KitchenDish']['id'] for item in eaten['playerPack'])
assert paid['playerPack'] == eaten['playerPack']

observations = {
    'entryPoint': 'Unity 6000.3.4f1, GameBootstrap with ordinary keyboard inputs',
    'seed': 65,
    'startingCheckpoint': 'WestBankSavedWalk20261129/archives/Paid, eight-dram handover after selected walk',
    'states': states,
    'interactionMenus': {name: snapshot(name) for name in (
        '01-kitchen-job', '02-closed-door-menu', '04-door-menu', '06-served-menu', '07-take-menu', '08-cooked-pack'
    )},
    'archivePins': {label: json.loads((run / 'archives' / label / 'receipt.json').read_text())['files']
                    for label in ('HeldForDoor', 'RoastedAtStove', 'Eaten')},
    'guard': record('guard-after'),
    'editorBefore': snapshot('environment-before'),
    'editorAfter': snapshot('environment-after'),
}
assert observations['editorBefore'] == observations['editorAfter']
assert not any(value['changed'] for value in observations['guard'].values())

for name, original in [('baseline', 'red'), ('verified', 'final')]:
    data = (run / f'{original}.xml').read_bytes()
    result = ET.fromstring(data)
    observations[name + 'Tests'] = {key: int(result.attrib[key]) for key in ('passed', 'failed', 'skipped')}
    (proof / f'native-{name}.xml.gz').write_bytes(gzip.compress(data, mtime=0))
assert observations['baselineTests'] == {'passed': 0, 'failed': 2, 'skipped': 0}
assert observations['verifiedTests'] == {'passed': 246, 'failed': 0, 'skipped': 1}

for screen in sorted((run / 'screens').glob('0*.png')):
    shutil.copyfile(screen, proof / screen.name)
observations['screenshotSHA256'] = {
    path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in sorted(proof.glob('*.png'))
}
assert len(observations['screenshotSHA256']) == 4
(proof / 'observations.json').write_text(json.dumps(observations, ensure_ascii=False, indent=2) + '\n')
print(observations['verifiedTests'], observations['guard'])
print('eaten', eaten['tick'], eaten['hp'], eaten['ColdResistance'])
