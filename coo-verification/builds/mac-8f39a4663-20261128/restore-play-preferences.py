import json
import plistlib
import subprocess
from pathlib import Path

run = Path(__file__).resolve().parent
names = ('com.DefaultCompany.2D-URP', 'unity.DefaultCompany.caves-of-ooo')
allowed = {
    'Screenmanager Fullscreen mode', 'Screenmanager Resolution Height',
    'Screenmanager Resolution Use Native', 'Screenmanager Resolution Width',
    'Screenmanager Window Position X', 'Screenmanager Window Position Y',
    'unity.player_session_count', 'unity.player_sessionid',
    'unity_connect.mega_session_id', 'unity_connect.session_id',
    'UnitySelectMonitor', 'CavesOfOoo.LastGameID', 'PT_Run',
}
expected_game=json.loads(Path('/Users/steven/coo-verification/runs/OlderdeepLampReadout20261128/archives/OlderdeepAdjacentLamp/receipt.json').read_text())['game']
receipt={}
for name in names:
    saved=run/(name+'-initial.plist')
    if not saved.is_file():
        continue
    initial=plistlib.loads(saved.read_bytes())
    after=plistlib.loads(subprocess.check_output(['defaults','export',name,'-']))
    changed=sorted(k for k in initial.keys()|after.keys() if initial.get(k)!=after.get(k))
    assert set(changed)<=allowed, (name,changed)
    if 'CavesOfOoo.LastGameID' in changed:
        assert name=='com.DefaultCompany.2D-URP' and after['CavesOfOoo.LastGameID']==expected_game
    if 'PT_Run' in changed:
        assert name=='unity.DefaultCompany.caves-of-ooo' and json.loads(after['PT_Run'])['Date'] >= int(saved.stat().st_mtime * 1000) - 1000
    if changed:
        subprocess.run(['defaults','import',name,str(saved)],check=True)
    assert plistlib.loads(subprocess.check_output(['defaults','export',name,'-']))==initial
    receipt[name]={'changedKeys':changed,'logicalRestoration':True}
(run/'preferences-restoration.json').write_text(json.dumps(receipt,indent=2)+'\n')
