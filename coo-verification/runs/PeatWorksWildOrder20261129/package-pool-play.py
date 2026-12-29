from pathlib import Path
import json
import shutil
import subprocess
import sys
import time

package = Path(sys.argv[1]).resolve()
expected_zone = 'Overworld.17.7.0'

def run(script, *args):
    subprocess.run([sys.executable, str(package / script), *args], check=True)

def snapshot_after_launch(label):
    run('package-play.py', 'launch', label)
    try:
        run('packaged_ui.py', label, 'keys', 'C')
        private_slot = package / 'private-home/Library/Application Support/com.DefaultCompany.2D-URP/Saves/c6079358f8fc4e4d83fd8416612932e3'
        player_log = package / f'player-{label}.log'
        for _ in range(45):
            log = player_log.read_text(errors='replace')
            if ('[SaveGame]' in log or '[Save]' in log) and expected_zone in log:
                break
            time.sleep(.30)
        run('packaged_ui.py', label, 'keys', 'Y', 'C', 'Y')
        run('packaged_ui.py', label, 'capture', 'mac-mire-pool.png')
        run('packaged_ui.py', label, 'keys', 'Escape', 'Escape', 'F5')
        expected_tick = 3410
        for _ in range(30):
            state = json.loads((private_slot/'Quick.json').read_text())
            if state['Turn'] == expected_tick:
                break
            time.sleep(.25)
        assert state['Turn']==expected_tick, state
        print(json.dumps({'privateSavedTick': state['Turn'], 'screenshot':'mac-mire-pool.png'}),flush=True)
    finally:
        run('package-play.py','stop',label)

def go():
    raw = package / 'prefs-raw-before'
    raw.mkdir(exist_ok=False)
    root = Path.home() / 'Library/Preferences'
    for name in ('com.DefaultCompany.2D-URP','unity.DefaultCompany.caves-of-ooo'):
        shutil.copyfile(root/(name+'.plist'), raw/(name+'.plist'))
    try:
        snapshot_after_launch('pool')
    finally:
        run('restore-play-preferences.py')
        import plistlib
        for original in raw.glob('*.plist'):
            actual = root / original.name
            assert plistlib.loads(original.read_bytes())==plistlib.loads(actual.read_bytes()),actual
            if original.read_bytes()!=actual.read_bytes(): shutil.copyfile(original,actual)
        run('package-play.py','preserve')

if __name__=='__main__':
    go()
