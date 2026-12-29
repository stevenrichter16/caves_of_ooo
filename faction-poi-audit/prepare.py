from pathlib import Path
import hashlib,json,shutil
src=Path('/Users/steven/caves-of-ooo');dst=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project');out=src/'Docs/Verification/FactionPOI/FP01-native-census'
paths={};changed=[]
for folder,patterns in [('Assets/Scripts',['*.cs']),('Assets/Editor',['*.cs']),('Assets/Resources/Content',['*.json'])]:
 for pattern in patterns:
  for p in (src/folder).rglob(pattern):
   rel=p.relative_to(src);h=hashlib.sha256(p.read_bytes()).hexdigest();paths[str(rel)]=h;q=dst/rel
   if not q.exists() or hashlib.sha256(q.read_bytes()).hexdigest()!=h:
    q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);changed.append(str(rel))
(out/'source-freeze.json').write_text(json.dumps({'sourceCount':len(paths),'paths':paths,'synchronized':changed},indent=2)+'\n')
print(json.dumps({'sources':len(paths),'synchronized':changed}))
