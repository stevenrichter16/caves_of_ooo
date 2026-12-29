from pathlib import Path
import json,subprocess,sys,re
from collections import Counter
out=Path(__file__).parent
items=[]
v='Docs/Verification/MachineSystems/'
rows=subprocess.check_output(['git','log','--since=2026-12-16T00:00:00-06:00','--reverse','--date=format-local:%H:%M','--pretty=%h %ad %s','--name-only','main'],text=True)
for line in rows.splitlines():
 if re.match(r'^[a-f0-9]{9,} [0-9]{2}:[0-9]{2} ',line):
  key,time,name=line.split(' ',2);item={'sha':key,'time':time,'subject':name,'docs':[],'images':[]};items.append(item)
 elif line.startswith(v):
  if line.lower().endswith(('.png','.jpg','.webp','.jpeg')):item['images'].append(line)
  elif line.lower().endswith('.md'):item['docs'].append(line)
for i,item in enumerate(items,1):
 item['id']=i
 print(i,','.join(Path(p).parent.name.replace('20261216','').replace('Combat','') for p in item['docs']),len(item['images']),' '.join(Path(p).stem for p in item['images']))
(out/'index.json').write_text(json.dumps(items,indent=1))
print(len(items),'changes,',sum(len(e['images']) for e in items),'images',sum(Path(p).stat().st_size for e in items for p in e['images'])//1024,'KB')
