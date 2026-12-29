from pathlib import Path
import shutil,json,hashlib
root=Path('/Users/steven/caves-of-ooo');dest=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project')
paths=set(json.loads(Path('/Users/steven/.cache/caves-of-ooo-validation/witness-intake/before/manifest.json').read_text()))
for folder in ['Assets/Scripts','Assets/Editor','Assets/Tests']:
    for p in (root/folder).rglob('*'):
        if p.is_file() and any(key in p.name for key in ['DrownedLedgerComposition','MarrowstyeComposition','DrownedLedgerVoxel','MarrowstyeVoxel','WitnessIntake']):
            paths.add(str(p.relative_to(root)))
receipt={}
for rel in sorted(paths):
    p=root/rel;q=dest/rel;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q)
    source=hashlib.sha256(p.read_bytes()).hexdigest()
    assert source==hashlib.sha256(q.read_bytes()).hexdigest(),rel
    receipt[rel]=source
Path('/Users/steven/.cache/caves-of-ooo-validation/witness-intake/latest-sync.json').write_text(json.dumps(receipt,indent=2)+'\n')
print('Synced and hash-verified',len(paths),'explicit task source/input paths.')
