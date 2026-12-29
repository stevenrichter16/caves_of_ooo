import hashlib,json,plistlib,subprocess
from pathlib import Path
folder=Path("/Users/steven/coo-verification/builds/mac-bac91380a-20261127")
app=folder/"CavesOfOoo.app"
pins=json.loads((folder/"input-pins.json").read_text())
project=Path("/Users/steven/coo-verification/mac-bac91380a-20261127")
changed=[name for name,sha in pins["pins"].items() if not (project/name).is_file() or hashlib.sha256((project/name).read_bytes()).hexdigest()!=sha]
runtime=[name for name in changed if name.startswith("Assets/Scripts/") and name.endswith(".cs")]
assert not runtime,runtime
old=Path(pins["previousApp"])
assert all((old/name).is_file() and hashlib.sha256((old/name).read_bytes()).hexdigest()==sha for name,sha in pins["previousAppPins"].items())
files={str(f.relative_to(app)):hashlib.sha256(f.read_bytes()).hexdigest() for f in app.rglob("*") if f.is_file()}
architectures={}
for f in app.rglob("*"):
 if f.is_file():
  b=f.read_bytes()[:4]
  if b in (b"\xca\xfe\xba\xbe",b"\xcf\xfa\xed\xfe",b"\xfe\xed\xfa\xcf"):
   arch=subprocess.check_output(["lipo","-archs",str(f)],text=True).strip()
   assert "arm64" in arch and "x86_64" in arch,(f,arch)
   architectures[str(f.relative_to(app))]=arch
domain=plistlib.loads((app/"Contents/Info.plist").read_bytes())["CFBundleIdentifier"]
prefs=subprocess.check_output(["defaults","export",domain,"-"])
(folder/"startup-prefs-before.plist").write_bytes(prefs)
normalRoots=[Path("/Users/steven/Library/Application Support/DefaultCompany/caves-of-ooo"),Path("/Users/steven/Library/Application Support/com.DefaultCompany.2D-URP")]
saves={str(f):hashlib.sha256(f.read_bytes()).hexdigest() for normal in normalRoots for f in normal.rglob("Quick.*") if f.is_file()}
(folder/"startup-saves-before.json").write_text(json.dumps(saves,indent=2))
assert saves,"No ordinary save choice safe for boot"
exe=app/"Contents/MacOS/caves-of-ooo"
p=subprocess.Popen([str(exe),"-logFile",str(folder/"player-startup.log"),"-screen-fullscreen","0","-screen-width","1280","-screen-height","720"],stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,start_new_session=True)
record={"pid":p.pid,"exe":str(exe),"domain":domain,"build":json.loads((folder/"build-report.json").read_text()),"committedSourcePins":len(pins["pins"]),"sourceChangedAfterBuild":changed,"runtimeChangedAfterBuild":runtime,"playerPins":files,"previousFilesVerified":len(pins["previousAppPins"]),"architectures":architectures,"normalSavePins":len(saves)}
(folder/"startup-work.json").write_text(json.dumps(record,indent=2))
print(json.dumps({"pid":p.pid,"newAppFiles":len(files),"previousVerified":len(pins["previousAppPins"]),"universalBinaries":len(architectures),"normalSaveFiles":len(saves),"sourceChanges":len(changed),"runtimeChanges":runtime}))

