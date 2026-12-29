from pathlib import Path
import sys, subprocess,hashlib,json,plistlib
r=Path(__file__).parent;release=Path.home()/'coo-builds/water-provisions-and-village-rest-20261214';app=release/'Caves of Ooo.app';p=plistlib.loads((app/'Contents/Info.plist').read_bytes()); pin=(release/'source-commit.txt').read_text().strip()
expected=(r/'release-pin').read_text().strip()
assert expected==pin and len(pin)==40
arch=subprocess.check_output(['lipo','-archs',str(app/'Contents/MacOS'/p['CFBundleExecutable'])],text=True).strip();assert set(arch.split())=={'x86_64','arm64'}
assert p['CFBundleIdentifier']=='com.DefaultCompany.2D-URP'
sig=subprocess.run(['codesign','--verify','--deep','--strict','--verbose=2',str(app)],capture_output=True,text=True,check=True).stderr
finger=json.loads((r/'production-before.json').read_text())
prod=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
assert all(hashlib.sha256((prod/k).read_bytes()).hexdigest()==v for k,v in finger.items())
receipt=f'{pin}\nUniversal Mac: {arch}\nBundle: {p["CFBundleIdentifier"]}\n{sig}All four production save files verified after packaging.\n'
(r/'public-mac-verification.txt').write_text(receipt);(r/'verified-public.txt').write_text(f'{app} at {pin[:9]}, universal x86_64 and arm64; verified strict signature and original bundle ID.\n')
print(receipt)
