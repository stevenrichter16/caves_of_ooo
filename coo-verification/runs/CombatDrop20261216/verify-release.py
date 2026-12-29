from pathlib import Path
import hashlib, subprocess as sp, json, plistlib
r=Path(__file__).parent
release=Path.home()/'coo-builds/combat-and-recovery-20261216'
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
markers=['Cooking needs no flame here.', 'cook >>', 'cook [', 'CookCount', 'DescribeCookingChoices', 'HasLooseStrap', 'Dismantling uses up the whole cart.', 'RestLabel', 'WakeName', 'CutTimber|', 'The pack lists each deposit within ', 'SpreadHint', 'The shoal is deep. Check for fish rings ', 'SecondQuote', 'This spot is flooded. Plant on the bank.', 'VisibleTraySource', 'DescribeScreening', 'One wet packet, ', 'PackVents', 'FeedEffect', 'CaptureTimberFuel', 'AdjacentPackStorage', 'OffersAdjacentDeposit', 'Pour >>', 'IWholeLineSpell', 'IReachAttackSkill', 'DirectHitText', 'SetThrowPreview', 'EQUIPMENT CHANGED', 'TryCommitEquipmentPlacement', 'DescribeSelection', 'The disarm was interrupted.', 'The drop was interrupted.', 'hooked digging claw', '% to swing', 'StillBound', 'TryBuildSelfDousingCommand', 'PlayHarnessKeyDriver']
hits={k:[] for k in markers}
for f in (app/'Contents').rglob('*.dll'):
    data=f.read_bytes()
    assert b'DropProbe' not in data and b'PlayHarnessKeyDriver' not in data
    for k in markers:
        if k.encode() in data or k.encode('utf-16le') in data: hits[k].append(f.name)
print(hits)
assert all(hits[k] for k in markers[:-1]) and not hits[markers[-1]]
original=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
finger=json.loads((r/'production-before.json').read_text())
assert len(finger)==4 and all(hashlib.sha256((original/k).read_bytes()).hexdigest()==v for k,v in finger.items())
assert not list(release.glob('packaging-workspace.*'))
assert not list(release.glob('build-input.*'))
assert 'Build Finished, Result: Success.' in (release/'build.log').read_text()
assert not any('PlayHarnessKeyDriver' in str(q) for q in app.rglob('*'))
assert sp.check_output(['git','rev-list','--count','d77ca9942..'+pinned],text=True).strip()=='23'
work=Path.home()/'coo-verification/mac-82f5cc2df-20261127'
assert all((work/a).is_dir() for a in ('ProjectSettings','Assets','Packages','Library'))
assert not (work/'Temp/UnityLockfile').exists()
assert (Path.home()/'coo-builds/combat-and-gear-20261216/Caves of Ooo.app/Contents/Info.plist').is_file()
report=dict(source=pinned,application=str(app),id=bundle,architectures=archs,signature='deep strict pass',tracked_markers=hits,normal_save_hashes_matched=len(finger),smoke='Private players with isolated slots. Public application not launched against normal save.')
print(pinned,archs,bundle,'save pins matched',len(finger))
files={}
libraries={}
for f in sorted(app.rglob('*')):
    k=str(f.relative_to(app))
    if f.is_symlink():
        files[k]={'symlink':str(f.readlink())}
        continue
    if not f.is_file():continue
    with f.open('rb') as stream:
        magic=stream.read(4)
        stream.seek(0)
        files[k]=hashlib.file_digest(stream,'sha256').hexdigest()
    if magic.hex() in ('cffaedfe','feedfacf','cefaedfe','feedface','cafebabe','bebafeca','cafebabf','bfbafeca'):
        if 'Mach-O' in sp.check_output(['file','-b',str(f)],text=True):
            libraries[k]=sp.check_output(['lipo','-archs',str(f)],text=True).strip().split()
assert str(exe.relative_to(app)) in libraries
nondual=[k for k,v in libraries.items() if not {'arm64','x86_64'}.issubset(v)]
assert not nondual and len(libraries)>=1
print(len(files),'pinned',len(libraries),'Mach-O files',len(nondual),'nondual',nondual[:4])
pin=release/'files-sha256.json'
pin.write_text(json.dumps(files,indent=2)+'\n')
report.update(mach_o=libraries,pinned_entries=len(files),file_manifest_sha256=hashlib.sha256(pin.read_bytes()).hexdigest())
(release/'verification.json').write_text(json.dumps(report,indent=2)+'\n')
