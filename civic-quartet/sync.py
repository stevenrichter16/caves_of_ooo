from pathlib import Path
import shutil,json,hashlib
root=Path('/Users/steven/caves-of-ooo');dest=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project');cache=Path('/Users/steven/.cache/caves-of-ooo-validation/civic-quartet')
paths=set(json.loads((cache/'before/manifest.json').read_text()))
for folder in ['Assets/Scripts','Assets/Editor','Assets/Tests','Assets/Resources/Content/Conversations']:
 for p in (root/folder).rglob('*'):
  if p.is_file() and any(p.name.startswith(key) for key in ['Gantry','TineComposition','TineVoxel','Quillhold','Tally','CivicQuartet']):paths.add(str(p.relative_to(root)))
receipt={}
for rel in sorted(paths):
 p=root/rel;q=dest/rel;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);source=hashlib.sha256(p.read_bytes()).hexdigest();assert source==hashlib.sha256(q.read_bytes()).hexdigest(),rel;receipt[rel]=source
(cache/'latest-sync.json').write_text(json.dumps(receipt,indent=2)+'\n');print('Synced',len(paths),'explicit task paths')
