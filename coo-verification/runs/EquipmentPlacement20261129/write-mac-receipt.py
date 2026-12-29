from pathlib import Path
import hashlib
import json
import subprocess
import sys

package = Path(sys.argv[1])
evidence = Path(sys.argv[2])
report = Path('/Users/steven/caves-of-ooo/Docs/Verification/EquipmentPlacement20261129')

def read(path):
    return json.loads(path.read_text())

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

standalone = read(evidence / 'equipment-proof.json')
safety = read(evidence / 'preservation.json')
pins = read(evidence / 'package-pins.json')
build = pins['build']
app = Path(build['output'])
assert app == package / 'CavesOfOoo.app' and build['result'] == 'Succeeded' and build['errors'] == 0
assert standalone['bodySummaryAbsent'] and set(standalone['hands']) == {'left', 'right'}
assert standalone['seedSave']['Turn'] == 5980 and safety['playerStopped']
assert safety['originalFixtureExact'] and safety['applicationsExact']
assert all(row['plistBytesRestored'] for row in safety['normalPreferences'].values())
assert all(set(arch) == {'arm64', 'x86_64'} for arch in pins['universalBinaries'].values())
subprocess.run(['/usr/bin/codesign', '--verify', '--deep', '--strict', str(app)], check=True)
receipt = {
    'commit': build['commit'], 'app': str(app), 'buildBytes': build['bytes'], 'buildWarnings': build['warnings'],
    'verifiedOn': subprocess.check_output(['/usr/sbin/sysctl', '-n', 'machdep.cpu.brand_string'], text=True).strip(),
    'binaryArchitectures': ['arm64', 'x86_64'], 'intelRuntimeChecked': False,
    'freshContinueTurn': standalone['seedSave']['Turn'], 'removedBodySummaryConfirmed': True,
    'leftAndRightGreatsword': standalone['hands'], 'signatureCheck': 'passed',
    'appFilesChecked': len(pins['appFiles']), 'universalBinariesChecked': len(pins['universalBinaries']),
    'normalSaveFilesPreserved': safety['normalSaveFiles'],
    'normalPreferencesPreserved': all(row['plistBytesRestored'] for row in safety['normalPreferences'].values()),
    'fixtureAndRetainedAppsPreserved': safety['originalFixtureExact'] and safety['applicationsExact'],
    'evidence': str(evidence),
    'evidenceHashes': {name: sha(evidence / name) for name in ('equipment-proof.json', 'preservation.json', 'package-pins.json',
                          'equipment-03-body-map.png', 'equipment-04-placement-dialog.png', 'equipment-05-placement-cancelled.png')},
}
(report / 'mac-receipt.json').write_text(json.dumps(receipt, indent=2) + '\n')
print(json.dumps({key: receipt[key] for key in ('commit', 'app', 'verifiedOn', 'normalSaveFilesPreserved')}))
