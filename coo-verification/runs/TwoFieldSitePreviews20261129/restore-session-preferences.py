from pathlib import Path
import json
import plistlib
import shutil
import subprocess

root=Path(__file__).parent
pinned=root/'preferences-before'
p=Path.home()/'Library/Preferences'
allowed={'PT_Run','unity.player_session_count','unity.player_sessionid','unity_connect.session_id','unity_connect.mega_session_id'}
fx='CavesOfOoo.Fx.'
owned_defaults={'Mode':2,'AnimationSpeed':1.0,'Speed':1.0,'Flash':.15000000596046448,'Shake':0.0,'SoundVolume':1.0}
out={}
for domain in ('unity.DefaultCompany.caves-of-ooo','com.DefaultCompany.2D-URP'):
    old=(pinned/(domain+'.export')).read_bytes()
    expected=plistlib.loads(old)
    current=plistlib.loads(subprocess.check_output(['defaults','export',domain,'-']))
    changes={k for k in expected.keys()|current.keys() if expected.get(k)!=current.get(k)}
    for key in changes-allowed:
        if key.startswith(fx) and key not in expected and current.get(key)==owned_defaults.get(key[len(fx):]):
            continue
        if key=='CavesOfOoo.LastGameID':
            owned={Path(json.loads(p.read_text())['data']['result']['target']).name for p in root.glob('fork-*.json') if p.stem in ('fork-causeway-cover','fork-causeway-exposed','fork-causeway-fresh','fork-stump','fork-stump-exposed')}
            if current.get(key) in owned:
                continue
        raise RuntimeError(f'Unowned preference changed in {domain} ({key})')
    if changes:
        subprocess.run(['defaults','import',domain,str(pinned/(domain+'.export'))],check=True)
    live=subprocess.check_output(['defaults','export',domain,'-'])
    assert plistlib.loads(live)==expected
    actual=p/(domain+'.plist')
    original=pinned/(domain+'.raw')
    assert plistlib.loads(actual.read_bytes())==plistlib.loads(original.read_bytes())==expected
    if actual.read_bytes()!=original.read_bytes():
        shutil.copyfile(original,actual)
    assert actual.read_bytes()==original.read_bytes()
    out[domain]={'matched':True,'ownedChangesRestored':sorted(changes)}
(root/'preference-restoration.json').write_text(json.dumps(out,indent=2)+'\n')
print(out)
