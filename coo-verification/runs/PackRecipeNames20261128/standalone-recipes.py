from pathlib import Path
import json
import plistlib
import subprocess
import sys
import time

scratch=Path(__file__).resolve().parent
run=Path((scratch/'package-path.txt').read_text().strip())
build=run/'CavesOfOoo.app'
identity=plistlib.loads((build/'Contents/Info.plist').read_bytes())
binary=build/'Contents/MacOS'/identity['CFBundleExecutable']
domain=identity['CFBundleIdentifier']
fixture=Path('/Users/steven/coo-verification/runs/SillHearthField20261127/archives/GrainCarried')
archive=json.loads((fixture/'receipt.json').read_text())
slot=run/'private-home/Library/Application Support'/domain/'Saves'/archive['game']/'Quick.json'
def player(step,*args):
    subprocess.run([sys.executable,str(run/'package-play.py'),step,*args],check=True)
def input_action(action,label,*args):
    process=json.loads((run/f'process-{label}.json').read_text())
    return subprocess.check_output([str(run/'native-input'),action,str(process['pid']),str(binary),*args],text=True).strip()
def snap(label,name):
    wid=input_action('window',label)
    path=run/f'{name}.png'
    subprocess.run(['/usr/sbin/screencapture','-x','-l',wid,str(path)],check=True)
    assert path.stat().st_size>25000
def play_first():
    player('launch','craft')
    try:
        input_action('keys','craft','C')
        time.sleep(1.4)
        input_action('keys','craft','I','Tab','Tab','Tab','Tab','P')
        snap('craft','01-recipes-standalone')
        input_action('keys','craft','Enter','F5')
        for _ in range(45):
            if json.loads(slot.read_text()).get('Turn')==4200:
                print('Private quicksave at 4200',flush=True)
                return
            time.sleep(.2)
        raise RuntimeError('Expected one world turn for shape haft')
    finally: player('stop','craft')
def fresh():
    player('launch','fresh')
    try:
        input_action('keys','fresh','C')
        time.sleep(1.4)
        input_action('keys','fresh','I','Tab')
        snap('fresh','02-new-process-haft-in-pack')
    finally: player('stop','fresh')
def restore_preferences():
    # The player can queue these ordinary runtime preference keys with macOS
    # even when its own data directory and saves are isolated.
    original=run/(domain+'-initial.plist')
    assert original.is_file()
    before=plistlib.loads(original.read_bytes())
    raw=subprocess.check_output(['defaults','export',domain,'-'])
    after=plistlib.loads(raw)
    changes={k for k in before.keys()|after.keys() if before.get(k)!=after.get(k)}
    allowed={'CavesOfOoo.LastGameID','Screenmanager Fullscreen mode','Screenmanager Resolution Height',
             'Screenmanager Resolution Use Native','Screenmanager Resolution Width','Screenmanager Window Position X',
             'Screenmanager Window Position Y','unity.player_session_count','unity.player_sessionid',
             'unity_connect.mega_session_id','unity_connect.session_id'}
    assert changes<=allowed,changes
    if changes:
        subprocess.run(['defaults','import',domain,str(original)],check=True)
    restored=plistlib.loads(subprocess.check_output(['defaults','export',domain,'-']))
    assert restored==before
    (run/'preferences-restoration.json').write_text(json.dumps({'domain':domain,'changedKeys':sorted(changes),'logicalRestoration':True},indent=2)+'\n')
def main():
    player('verify')
    try:
        play_first()
        fresh()
    finally:
        if (run/'normal-saves-before.json').is_file():
            restore_preferences()
            player('preserve')
main()
