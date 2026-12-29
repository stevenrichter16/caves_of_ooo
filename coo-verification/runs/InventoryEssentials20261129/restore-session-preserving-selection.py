from pathlib import Path
import hashlib
import json
import plistlib
import subprocess
import shutil

root = Path(__file__).parent
save_key = 'CavesOfOoo.LastGameID'
allowed = {'PT_Run','unity.player_session_count','unity.player_sessionid','unity_connect.session_id','unity_connect.mega_session_id'}
known_saves = json.loads((root/'guard-before.json').read_text())['quick']
results = {}
for domain in ('unity.DefaultCompany.caves-of-ooo','com.DefaultCompany.2D-URP'):
    pinned = root/'preferences-before'/f'{domain}.export'
    prior = plistlib.loads(pinned.read_bytes())
    current = plistlib.loads(subprocess.check_output(['defaults','export',domain,'-']))
    actual = Path.home()/'Library/Preferences'/f'{domain}.plist'
    changed = {key for key in prior.keys()|current.keys() if prior.get(key)!=current.get(key)}
    expected = dict(prior)
    selection = None
    if save_key in changed:
        value = current.get(save_key)
        matches = [Path(name) for name, sha in known_saves.items() if name.endswith(f'/{value}/Quick.sav.gz')
                   and hashlib.sha256(Path(name).read_bytes()).hexdigest() == sha]
        if not matches:
            raise RuntimeError(f'Unrecognized live Save selection in {domain}')
        expected[save_key] = value
        selection = 'Prior normal save, unchanged bytes'
        changed.remove(save_key)
    if not changed.issubset(allowed):
        raise RuntimeError(f'Unowned preferences changed: {sorted(changed-allowed)}')
    if changed:
        request = root/f'{domain}.expected.plist'
        request.write_bytes(plistlib.dumps(expected))
        subprocess.run(['defaults','import',domain,str(request)],check=True)
    assert plistlib.loads(subprocess.check_output(['defaults','export',domain,'-'])) == expected
    assert plistlib.loads(actual.read_bytes()) == expected
    original = root/'preferences-before'/f'{domain}.raw'
    if selection is None and actual.read_bytes() != original.read_bytes():
        shutil.copyfile(original,actual)
    results[domain] = {'expectedValuesMatched':True,'exactOriginalBytes':actual.read_bytes()==original.read_bytes(),
                       'sessionKeysRestored':sorted(changed),'preservedSelection':selection}
(root/'preference-restoration.json').write_text(json.dumps(results,indent=2)+'\n')
print(results)
