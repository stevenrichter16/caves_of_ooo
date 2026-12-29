from pathlib import Path
import hashlib, json, plistlib, subprocess, time

run=Path(__file__).resolve().parent
previous=run.parents[1]/'builds/mac-a6534b3a2-20261128'
domain='unity.DefaultCompany.caves-of-ooo'
reference=previous/(domain+'-initial.plist')
expected=plistlib.loads(reference.read_bytes())
actual=plistlib.loads(subprocess.check_output(['defaults','export',domain,'-']))
changes=sorted(k for k in expected.keys()|actual.keys() if expected.get(k)!=actual.get(k))
known={'PT_Run','unity.player_session_count','unity.player_sessionid','unity_connect.session_id','unity_connect.mega_session_id'}
fx='CavesOfOoo.Fx.'
owned_defaults={'Mode':2,'AnimationSpeed':1.0,'Speed':1.0,'Flash':.15000000596046448,'Shake':0.0,'SoundVolume':1.0}
for key in changes:
    if key.startswith(fx):
        assert key not in expected and actual[key]==owned_defaults.get(key[len(fx):]),(key,actual.get(key))
        known.add(key)
if 'CavesOfOoo.LastGameID' in changes:
    fixture=json.loads((run/'fork-receipt.json').read_text())['data']['result']['target']
    assert actual['CavesOfOoo.LastGameID']==Path(fixture).name
    known.add('CavesOfOoo.LastGameID')
assert set(changes)<=known,changes
if 'PT_Run' in changes:
    stamp=json.loads(actual['PT_Run'])['Date']
    assert 1795859930000<stamp<int(time.time()*1000)+1000,stamp
for key in changes:
    if key.startswith(fx) and key not in expected:
        subprocess.run(['defaults','delete',domain,key],check=True)
if changes:
    subprocess.run(['defaults','import',domain,str(reference)],check=True)
assert plistlib.loads(subprocess.check_output(['defaults','export',domain,'-']))==expected
previous_pins=json.loads((previous/'player-plist-before.json').read_text())
current_protection=Path('/Users/steven/coo-verification/runs/LegacyMenuPolish20261128')
pins={p:hashlib.sha256((current_protection/(Path(p).name+'.post-restore')).read_bytes()).hexdigest() for p in previous_pins}
verified={name:Path(name).is_file() and hashlib.sha256(Path(name).read_bytes()).hexdigest()==digest for name,digest in pins.items()}
assert all(verified.values()),verified
result={'restoredOwnedRunKeys':changes,'initialPreferenceFileBytesMatch':verified}
(run/'preference-restoration.json').write_text(json.dumps(result,indent=2)+'\n')
print(result)
