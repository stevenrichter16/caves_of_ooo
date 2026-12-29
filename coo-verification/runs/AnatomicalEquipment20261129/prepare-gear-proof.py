from pathlib import Path
import gzip
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).parent
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/EquipmentQuickRead20261129')
names = ('01-flaming-sword', '02-coldward-cloak', '03-torch')

def read(name):
    return json.loads((run / f'{name}.json').read_text())

native = (run / 'gear-details-checks.xml').read_bytes()
icon = (run / 'icon-control.xml').read_bytes()
reports = {}
for title, xml in [('native-tests', native), ('icon-control', icon)]:
    root = ET.fromstring(xml)
    reports[title] = {'counts': {k: int(root.get(k)) for k in ('passed', 'failed', 'skipped')},
                      'failures': {row.get('name'): row.findtext('failure/message')
                                   for row in root.iter('test-case') if row.get('result') == 'Failed'}}
assert reports['native-tests']['counts'] == {'passed': 535, 'failed': 1, 'skipped': 0}, reports
assert reports['native-tests']['failures'] == reports['icon-control']['failures'], reports
assert reports['native-tests']['failures'].keys() == {'EveryPortableBlueprintAndStorageOwnerHasAnIcon'}, reports
assert 'Verified three selected gear views.' in (run / 'gear-details-native.log').read_text()
before = read('gear-details-environment-before')['data']['result']
after = read('gear-details-environment-after')['data']['result']
assert before == after
guard = read('guard-after')
assert not any(row['changed'] for row in guard.values())
observations = {
    'fixtureTurn': 5980, 'authoredToolSpareSetup': read('gear-details-00-supplied-spares')['data']['result'],
    'normalEditorSettingsPreserved': before == after, 'guard': guard, 'reports': reports,
    'views': {},
}
for name in names:
    title = f'gear-details-{name}'
    screenshot = shutil.copyfile(run / 'screens' / f'{title}.png', proof / f'{title}.png')
    observations['views'][name] = {
        'snapshot': read(f'{title}-painted')['data']['result'],
        'screenshotSha256': hashlib.sha256(Path(screenshot).read_bytes()).hexdigest(),
    }
(proof / 'observations.json').write_text(json.dumps(observations, ensure_ascii=False, indent=2) + '\n')
(proof / 'native-tests.xml.gz').write_bytes(gzip.compress(native, mtime=0))
print(reports['native-tests']['counts'], guard)
