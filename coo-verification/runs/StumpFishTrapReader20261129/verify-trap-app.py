from pathlib import Path
import hashlib,json,plistlib,shutil,subprocess,sys,time

root=Path(__file__).resolve().parent
label='stump-overview'
marker='50e670c30b6d48feb82756df64bd1cbc'
zone='Overworld.2.5.0'
save=root/'private-home/Library/Application Support/com.DefaultCompany.2D-URP/Saves'/marker/'Quick.json'
log=root/f'player-{label}.log'

def run(script,*args):
    subprocess.run([sys.executable,str(root/script),*args],check=True)
def keys(*args):
    run('packaged_ui.py',label,'keys',*args)
def until(probe,timeout=16):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        if value:=probe():return value
        time.sleep(.25)
    raise TimeoutError(f'{probe!r} timed out for {label}')

raw=root/'prefs-raw-before'
raw.mkdir(exist_ok=False)
preferences=Path.home()/'Library/Preferences'
for name in ('com.DefaultCompany.2D-URP','unity.DefaultCompany.caves-of-ooo'):
    f=preferences/(name+'.plist')
    shutil.copyfile(f,raw/f.name)
try:
    run('package-play.py','launch',label)
    keys('C')
    def loaded():
        lines=[line for line in log.read_text(errors='replace').splitlines()
               if zone in line and ('[SaveGame]' in line or '[Save]' in line)]
        return lines or None
    time.sleep(1.4)
    saved_lines=loaded() or []
    keys('C','Right','X')
    screenshot='mac-stump-trap-overview.png'
    run('packaged_ui.py',label,'capture',screenshot)
    # Exit Examine and the action menu, then write a private save.
    before=json.loads(save.read_text())
    keys('Escape','Escape','F5')
    def written():
        try:
            post=json.loads(save.read_text())
        except (OSError,ValueError):
            return None
        return post if post['SaveTimestampUtc']!=before['SaveTimestampUtc'] else None
    post=until(written)
    assert post['Turn']==8450 and post['ActiveZoneID']==zone and post['HPSummary']=='38/40',post
    observed={'loadedLines':saved_lines,'privateSavedTick':post['Turn'],'zone':zone,'hp':post['HPSummary'],
              'nativeKeys':['C to Continue','C','Right','X','Escape','Escape','F5'],
              'screenshot':screenshot,'screenshotSha256':hashlib.sha256((root/screenshot).read_bytes()).hexdigest()}
    (root/'mac-stump-play.json').write_text(json.dumps(observed,indent=2)+'\n')
    print(observed,flush=True)
finally:
    if (root/f'process-{label}.json').is_file():
        run('package-play.py','stop',label)
    if (root/'normal-saves-before.json').is_file():
        run('restore-play-preferences.py')
        for snapshot in raw.glob('*.plist'):
            f=preferences/snapshot.name
            assert plistlib.loads(snapshot.read_bytes())==plistlib.loads(f.read_bytes()),f
            if snapshot.read_bytes()!=f.read_bytes():
                shutil.copyfile(snapshot,f)
        run('package-play.py','preserve')
