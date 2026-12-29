from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/AnatomicalEquipment20261129')


def read(name):
    return json.loads((run / f'{name}.json').read_text())


def state(name):
    return read(name)['data']['result']


names = (
    '00-earned-continue', '01-original-body-map', '02-all-gear', '03-hand-selected', '04-fits-selected-hand',
    '05-pointer-enters-available-gear', '06-greatsword-before-confirm', '07-exact-displacement-confirmation',
    '08-cancel-keeps-current', '09-committed-by-keyboard', '10-world-after-equip', '11-fresh-continue',
)
observations = {name: state(f'equipment-{name}') for name in names}
original, hover, swap, cancel, commit, restored = (observations[name] for name in (
    '00-earned-continue', '05-pointer-enters-available-gear', '07-exact-displacement-confirmation',
    '08-cancel-keeps-current', '09-committed-by-keyboard', '11-fresh-continue',
))
assert hover['panel'] == 0 and hover['gearFocus'] and hover['selectedBlueprint'] == 'Torch'
assert not hover['mouse']['pressed'] and not hover['equipPopup'] and hover['confirm'] is None
assert hover['tick'] == original['tick'] == cancel['tick'] == restored['tick'] == 5980
assert original['worn'] == hover['worn'] == cancel['worn']
assert not any(label.strip().lower().startswith(('selected ', 'wearing ')) for label in hover['labels'])
assert {item['blueprint'] for item in hover['gear'] if item['id'] is not None} == {'Greatsword', 'Torch'}
assert {entry['item'] for entry in swap['confirm']['replacements']} == {'2703', '2704'}
assert commit['worn'] == restored['worn'] and commit['pack'] == restored['pack']
assert {row['partId'] for row in restored['worn'] if row['id'] == '17880'} == {7, 8}
assert {item['id'] for item in restored['pack']} >= {'2703', '2704'}

proof.mkdir(parents=True, exist_ok=True)
proof_record = {
    'entryPoint': 'Unity 6000.3.4f1 GameBootstrap with keyboard and pointer input',
    'fixture': 'PeatWorksSupply20261129/archives/AuthorizedRepaired',
    'controlledSpares': state('equipment-02-controlled-spares'),
    'pointerMovement': state('equipment-05-queued-pointer'),
    'states': observations,
    'guard': read('guard-after'),
    'before': state('equipment-environment-before'),
    'after': state('equipment-environment-after'),
    'afterEquipSavePins': json.loads((run / 'archives/EquipmentFinalLayout/receipt.json').read_text())['files'],
}
assert proof_record['before'] == proof_record['after']
assert not any(entry['changed'] for entry in proof_record['guard'].values())
for name, original in [('native-tests', 'equipment-checks'), ('icon-control', 'icon-control')]:
    data = (run / (original + '.xml')).read_bytes()
    result = ET.fromstring(data)
    failures = {case.attrib['name']: case.findtext('failure/message') for case in result.iter('test-case') if case.attrib['result'] == 'Failed'}
    proof_record[name] = dict(counts={key: int(result.attrib[key]) for key in ('passed', 'failed', 'skipped')}, failures=failures)
    (proof / f'{name}.xml.gz').write_bytes(gzip.compress(data, mtime=0))
assert proof_record['native-tests']['counts'] == {'passed': 459, 'failed': 1, 'skipped': 0}
assert proof_record['icon-control']['failures'] == proof_record['native-tests']['failures']

for path in (run / 'screens').glob('0[2-6]-*.png'):
    shutil.copyfile(path, proof / path.name)
proof_record['screenshots'] = {path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in sorted(proof.glob('*.png'))}
assert len(proof_record['screenshots']) == 5
(proof / 'observations.json').write_text(json.dumps(proof_record, ensure_ascii=False, indent=2) + '\n')
print(proof_record['guard'], proof_record['native-tests']['counts'], proof_record['afterEquipSavePins'])
