from pathlib import Path
import hashlib
import json
import shutil

run = Path(__file__).parent / 'packaged-dry-hem-zjg_fxoj'
proof = Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/DryHemProduce20261129')


def read(name):
    return json.loads((run / name).read_text())


package = read('package-pins.json')
preservation = read('preservation.json')
generated_settings = {n for n in package['stagingImportChanges'] if not n.endswith('.meta')}
assert generated_settings == {
    'Assets/Settings/UniversalRP.asset', 'Assets/UniversalRenderPipelineGlobalSettings.asset',
    'ProjectSettings/ProjectSettings.asset', 'ProjectSettings/UnityConnectSettings.asset',
}
files = {}
for origin, dest in {
    'take-03-serving-ready.png': '05-mac-stove-ready.png',
    'restart-04-inventory.png': '06-mac-serving-after-restart.png',
}.items():
    shutil.copyfile(run / origin, proof / dest)
    files[dest] = hashlib.sha256((proof / dest).read_bytes()).hexdigest()
receipt = {
    'app': package['build']['output'],
    'host': 'Apple M5, macOS',
    'build': {k: package['build'][k] for k in ('commit', 'result', 'errors', 'warnings', 'bytes', 'seconds')},
    'buildReportSha256': package['buildReportSha256'],
    'inputManifestSha256': package['inputManifestSha256'],
    'files': {'inputs': package['committedInputs'], 'app': len(package['appFiles']),
              'retainedAppFiles': package['retainedAppFiles']},
    'buildGeneratedSettings': sorted(generated_settings),
    'buildGeneratedMetadataCount': len(package['stagingImportChanges']) - len(generated_settings),
    'universalBinaries': package['universalBinaries'],
    'stoveTick': read('fixture.json')['save']['Turn'],
    'afterCollect': read('private-save-after-take.json'),
    'preservation': preservation,
    'screenshots': files,
    'localNativeEvidence': str(run),
}
assert receipt['stoveTick'] == 2440 and receipt['afterCollect']['metadata']['Turn'] == 2450
(proof / 'mac-receipt.json').write_text(json.dumps(receipt, indent=2) + '\n')
print(receipt['build'], receipt['files']['app'], receipt['buildGeneratedMetadataCount'])
