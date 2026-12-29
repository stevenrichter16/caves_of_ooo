from pathlib import Path
import hashlib, subprocess as sp, json, plistlib
r=Path(__file__).parent
release=Path.home()/'coo-builds/trail-and-camp-20261215'
app=release/'Caves of Ooo.app'
meta=plistlib.loads((app/'Contents/Info.plist').read_bytes())
bundle=meta['CFBundleIdentifier']
assert bundle=='com.DefaultCompany.2D-URP'
sp.run(['codesign','--verify','--deep','--strict',str(app)],check=True)
exe=app/'Contents/MacOS'/meta['CFBundleExecutable']
archs=sp.check_output(['lipo','-archs',str(exe)],text=True).strip().split()
assert set(archs)=={'arm64','x86_64'}
pinned=(release/'source-commit.txt').read_text().strip()
assert pinned==(r/'pushed-commit').read_text().strip()==sp.check_output(['git','ls-remote','origin','refs/heads/main'],text=True).split()[0]
markers=['UnpackTrapFish|','RainCollectorPart','TryFromPack','EmergencyDousingActions','UnpackTray|','mark a trail note here','plant in the bed to the ','Too wet. Dry it to 35% moisture or less.', 'DryGear|','all the rain it can for now.','AirOutHere|','FairWeatherDryingPart','PlayHarnessKeyDriver']
hits={k:[] for k in markers}
for f in (app/'Contents').rglob('*.dll'):
    data=f.read_bytes()
    for k in markers:
        if k.encode() in data or k.encode('utf-16le') in data: hits[k].append(f.name)
print(hits)
assert all(hits[k] for k in markers[:-1]) and not hits[markers[-1]]
original=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
finger=json.loads((r/'production-before.json').read_text())
assert len(finger)==4 and all(hashlib.sha256((original/k).read_bytes()).hexdigest()==v for k,v in finger.items())
assert not list(release.glob('packaging-workspace.*'))
assert (Path.home()/'coo-builds/outdoor-actions-20261215/Caves of Ooo.app/Contents/Info.plist').is_file()
report=dict(source=pinned,application=str(app),id=bundle,architectures=archs,signature='deep strict pass',tracked_markers=hits,normal_save_hashes_matched=len(finger),smoke='Private players with isolated slots. Public application not launched against normal save.')
(release/'verification.json').write_text(json.dumps(report,indent=2)+'\n')
print(pinned,archs,bundle,'save pins matched',len(finger))
