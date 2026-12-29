from pathlib import Path
import hashlib, json, os, plistlib, shutil, subprocess, time
home=Path.home()
out=home/'coo-builds/playable-bfcca7cdd'
app=out/'Caves of Ooo.app'
desktop=home/'Desktop/Caves of Ooo - December 13.app'
assert app.is_dir() and not desktop.exists()
info=plistlib.loads((app/'Contents/Info.plist').read_bytes())
assert info['CFBundleIdentifier']=='com.DefaultCompany.2D-URP'
assert info['CFBundleExecutable']=='caves-of-ooo'
arch=subprocess.check_output(['lipo','-archs',app/'Contents/MacOS'/info['CFBundleExecutable']],text=True).split()
assert {'arm64','x86_64'}==set(arch),arch
app.rename(desktop)
subprocess.run(['codesign','--verify','--deep','--strict',desktop],check=True)
exe=desktop/'Contents/MacOS'/info['CFBundleExecutable']
log=out/'title-launch.log'
subprocess.run(['/usr/bin/open','-a',desktop,'--args','-logFile',log],check=True)
pid=None;window=None
viewer=home/'coo-verification/runs/StandaloneMac4d4b20261129/route-input'
for _ in range(40):
 for row in subprocess.check_output(['ps','-ax','-o','pid=,comm='],text=True).splitlines():
  two=row.strip().split(None,1)
  if len(two)==2 and two[1]==str(exe):
   pid=two[0]
   result=subprocess.run([viewer,'window',pid,exe],capture_output=True,text=True)
   if result.returncode==0:window=result.stdout.strip()
 if window and log.exists() and 'Bootstrap' in log.read_text(errors='replace'):break
 time.sleep(0.5)
assert window and pid, (pid,window)
print('Launched exact app',desktop,pid,'window',window,flush=True)
time.sleep(1.5)
subprocess.run(['screencapture','-x','-o','-l',window,out/'title-screen.png'],check=True)
before=json.loads((out/'saves-before.json').read_text())
roots=[home/'Library/Application Support/DefaultCompany/caves-of-ooo/Saves',home/'Library/Application Support/com.DefaultCompany.2D-URP/Saves']
after={str(p):hashlib.sha256(p.read_bytes()).hexdigest() for r in roots for p in r.rglob('*') if p.is_file()}
assert before==after, 'Save files changed since before launch'
launchlog=log.read_text(errors='replace')
assert '[Bootstrap] FATAL' not in launchlog and 'NullReferenceException:' not in launchlog
receipt={'app':str(desktop),'commit':(out/'source-commit.txt').read_text().strip(),'architectures':arch,'applicationIdentifier':info['CFBundleIdentifier'],'pid':pid,'window':window,'normalSaveFilesVerified':len(before)}
(out/'launch-check.json').write_text(json.dumps(receipt,indent=2))
print(json.dumps(receipt))
