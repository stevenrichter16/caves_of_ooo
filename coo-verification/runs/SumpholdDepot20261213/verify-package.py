from pathlib import Path
import hashlib,json,subprocess,plistlib
r=Path.home()/'coo-builds/garden-and-freight-20261213'
app=r/'Caves of Ooo.app'
with (app/'Contents/Info.plist').open('rb') as f:info=plistlib.load(f)
old=r.parent/'peat-works-payment-20261213/Caves of Ooo.app'
with (old/'Contents/Info.plist').open('rb') as f:prior=plistlib.load(f)
assert info['CFBundleIdentifier']==prior['CFBundleIdentifier']
exe=app/'Contents/MacOS'/info['CFBundleExecutable']
s=subprocess.check_output(['lipo','-archs',str(exe)],text=True).strip()
assert set(s.split())=={'arm64','x86_64'},s
subprocess.run(['codesign','--verify','--deep','--strict',str(app)],check=True)
b=Path.home()/'Documents/Caves of Ooo Save Backups/2026-12-13 185058 - Current Traveler'
slot='d7b0103b7d1e435eb34962bece31b0bb';live=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves'/slot
manifest=json.loads((b/'checksums.json').read_text());digest=lambda x:hashlib.sha256(x.read_bytes()).hexdigest()
assert len(manifest)==4 and all(digest(live/k)==digest(b/slot/k)==v for k,v in manifest.items())
assert not list(r.glob('build-input.*')) and not list(r.glob('packaging-workspace.*'))
print('Verified',s,info['CFBundleIdentifier'],r.joinpath('source-commit.txt').read_text().strip(),'and four production files')
