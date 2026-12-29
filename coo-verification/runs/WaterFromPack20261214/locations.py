from plants import *
from collections import Counter
files={}
for p in r.parent.glob('*2026121*/*/*/Quick.json'):
 try:
  d=json.loads(p.read_text())
  if d['GameID'] not in ('c6079358f8fc4e4d83fd8416612932e3','50e670c30b6d48feb82756df64bd1cbc','d7b0103b7d1e435eb34962bece31b0bb'):continue
  if not d['ActiveZoneID'].startswith('Overworld.'):continue
  files.setdefault((d['GameID'],d['ActiveZoneID'],d['Turn']//1000),p.parent.parent)
 except Exception:pass
print('sample',len(files))
for p in list(files.values())[:130]:
 try:
  a=read(p);f=a['field_ref'];px,py=a['cells'][a['pid']];pack=[bp for i,bp,b in a['entries'].values()if f(b,'InInventory')==a['pid']]
  found=sorted((max(abs(x-px),abs(y-py)),x,y,i,bp) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] for x,y in [a['cells'][k]] if bp in ('Tree','HollowLog','DeadTree','GleanersDryBranch','RepairTimberPile'))
  if found and 'Hatchet' in pack:print(p.relative_to(r.parent),a['metadata']['ActiveZoneID'],(px,py),found[0])
 except Exception:pass
