from pathlib import Path
import json,hashlib,shutil
r=Path('/Users/steven/caves-of-ooo');c=Path('/Users/steven/.cache/caves-of-ooo-validation/debug-invincibility');clone=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project')
paths=set(json.loads((c/'before/manifest.json').read_text()))
for parent in ['Assets/Scripts','Assets/Tests']:
 for p in (r/parent).rglob('DebugInvincibility*'):
  if p.is_file():paths.add(str(p.relative_to(r)))
out={}
for p in sorted(paths):
 dst=clone/p;dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(r/p,dst);out[p]=hashlib.sha256(dst.read_bytes()).hexdigest()
(c/'latest-sync.json').write_text(json.dumps(out,indent=2)+'\n');print('Synced',len(paths),'task paths')
