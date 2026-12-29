from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/PeatWorksSupply20261129')
proof.mkdir(parents=True, exist_ok=True)


def record(name):
    return json.loads((run / f'{name}.json').read_text())


def state(name):
    return record(name)['data']['result']


def tile(state, xy):
    return next(cell for cell in state['northBend'] if (cell['x'], cell['y']) == xy)


def volume(state, xy, identity=None):
    return next((owner['volume'] for owner in tile(state, xy)['occupants']
                 if owner['volume'] is not None and (identity is None or owner['ID'] == identity)), None)


def stock(state):
    box = next(entry for entry in state['boxes'] if entry['at'] == [54, 5])
    assert len(box['contents']) == 1 and box['contents'][0]['ID'] == '9873'
    return box['contents'][0]


observations = {
    'entryPoint': 'Unity 6000.3.4f1 GameBootstrap with ordinary keyboard input',
    'startingArchive': 'PeatWorksOpenedCrossing20261129/SouthApproachCleared, seed 65',
    'sourcePins': record('setup-fork')['data']['result'],
    'suppliedItem': state('setup-01-test-supplied-box'),
    'matchedSetup': state('setup-08-matched'),
    'authorization': state('authorized-04-assigned'),
    'guard': record('guard-after'),
    'environmentBefore': {stage: state(stage + '-environment-before') for stage in ('setup','authorized','baseline')},
    'environmentAfter': {stage: state(stage + '-environment-after') for stage in ('setup','authorized','baseline')},
    'branches': {},
    'archivePins': {},
}
assert observations['environmentBefore'] == observations['environmentAfter']
assert not any(value['changed'] for value in observations['guard'].values())
assert volume(observations['matchedSetup'], (53, 3), '17833') == 12
assert volume(observations['matchedSetup'], (52, 3)) == 4
assert stock(observations['matchedSetup'])['volume'] == 0

for label in ('baseline', 'authorized'):
    states = {suffix: state(f'{label}-{suffix}') for suffix in (
        '02-booked', '05-wait-off-the-route', '07-exact-clay-picked-up', '08-delivered',
        '09-paid-once', '10-same-two-measures-handed-over', '11-rig-repaired', '12-continue-proof',
    )}
    trail_file = run / f'{label}-action-trail.jsonl'
    trail = [json.loads(line) for line in trail_file.read_text().splitlines()]
    crossings = [entry['tick'] for entry in trail if entry['buyer']['at'] == [53, 3]
                 and entry['order']['phase'] == 'Returning' and any(obj['ID'] == '17865' for obj in entry['buyer']['pack'])]
    for suffix in ('11-rig-repaired', '12-continue-proof'):
        branch = states[suffix]
        assert branch['rig']['repaired'] and branch['purse'] == 16
        assert volume(branch, (52, 3)) == 4 and volume(branch, (34, 8), '16178') == 60
        assert stock(branch)['volume'] == (12 if label == 'authorized' else 0)
        assert volume(branch, (53, 3), '17833') == (None if label == 'authorized' else 12)
    assert bool(crossings) == (label == 'authorized'), crossings
    observations['branches'][label] = {
        'states': states,
        'loadedEastCrossingTicks': crossings,
        'movementSamples': len(trail),
        'bookingTick': states['02-booked']['tick'],
        'pickupTick': states['07-exact-clay-picked-up']['tick'],
        'deliveryTick': states['08-delivered']['tick'],
        'actionTrailSha256': hashlib.sha256(trail_file.read_bytes()).hexdigest(),
    }
    (proof / f'{label}-action-trail.jsonl.gz').write_bytes(gzip.compress(trail_file.read_bytes(), mtime=0))

for label in ('MatchedNorthShed', 'BaselineRepaired', 'AuthorizedRepaired'):
    observations['archivePins'][label] = json.loads((run / 'archives' / label / 'receipt.json').read_text())['files']

for name, original in [('baseline', 'red'), ('verified', 'final')]:
    data = (run / f'{original}.xml').read_bytes()
    result = ET.fromstring(data)
    observations[name + 'Tests'] = {key: int(result.attrib[key]) for key in ('passed', 'failed', 'skipped')}
    (proof / f'native-{name}.xml.gz').write_bytes(gzip.compress(data, mtime=0))
assert observations['verifiedTests']['failed'] == 0

for name in ('01-place-the-supply-box', 'authorized-02-choose-the-native-twelve-unit-pool',
             'authorized-03-ressa-opens-the-crossing', 'authorized-05-repair-the-original-rig'):
    shutil.copyfile(run / 'screens' / f'{name}.png', proof / f'{name}.png')
observations['screenshotSHA256'] = {
    img.name: hashlib.sha256(img.read_bytes()).hexdigest() for img in sorted(proof.glob('*.png'))
}
(proof / 'observations.json').write_text(json.dumps(observations, ensure_ascii=False, indent=2) + '\n')
print({mode: {key: value for key, value in result.items() if key != 'states'}
       for mode, result in observations['branches'].items()})
print(observations['baselineTests'], observations['verifiedTests'], observations['guard'])
