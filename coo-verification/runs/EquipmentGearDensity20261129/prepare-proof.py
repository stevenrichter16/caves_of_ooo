from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/EquipmentGearDensity20261129')

def data(name):
    return json.loads((run/f'{name}.json').read_text())['data']['result']

def tests(file):
    body = file.read_bytes()
    xml = ET.fromstring(body)
    return body, {key: int(xml.get(key)) for key in ('passed','failed','skipped')}, {
        case.get('name'): case.findtext('failure/message') for case in xml.iter('test-case') if case.get('result') == 'Failed'}

xml, counts, faults = tests(run/'checks.xml')
_, _, icon_faults = tests(run.with_name('AnatomicalEquipment20261129')/'icon-control.xml')
assert counts == {'passed': 360, 'failed': 1, 'skipped': 0} and faults == icon_faults, (counts,faults)
assert 'Verified three selected gear views.' in (run/'native-density.log').read_text()
assert data('gear-details-environment-before') == data('gear-details-environment-after')
guard = json.loads((run/'guard-after.json').read_text())
assert all(not item['changed'] for item in guard.values())
proof_record = {'fixture': 'PeatWorksSupply20261129/archives/AuthorizedRepaired', 'counts': counts, 'knownIconFailure': faults,
                'nativeControls': data('gear-details-00-supplied-spares'), 'preservation': guard, 'screens': {}}
for key in ('01-flaming-sword','02-coldward-cloak','03-torch'):
    name = f'gear-details-{key}'
    frame = run/'screens'/f'{name}.png'
    shot = proof/f'{name}.png'
    data_snapshot = data(f'{name}-painted')
    assert data_snapshot['tick'] == 5980
    rows = {round(x['y']/3)*3 for x in data_snapshot['labels'] if 182 <= x['y'] < 458 and x['x'] < 1040}
    assert len(rows) == 12
    shutil.copyfile(frame, shot)
    proof_record['screens'][key] = {'visibleListRows': len(rows), 'snapshot': data_snapshot, 'sha256': hashlib.sha256(shot.read_bytes()).hexdigest()}
(proof/'observations.json').write_text(json.dumps(proof_record, indent=2) + '\n')
(proof/'checks.xml.gz').write_bytes(gzip.compress(xml, mtime=0))
print(counts, guard)
