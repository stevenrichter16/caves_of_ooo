from field import *
from collections import defaultdict
base=r.parent
rows=re.findall(r'"([A-Z]{20})"',next(Path('/Users/steven/caves-of-ooo/Assets/Scripts').rglob('WorldMapAuthoring.cs')).read_text())[:20]
print(len(rows),rows[-4:])
paths=sorted(base.glob('*2026*/*/*/Quick.json'),reverse=True)+sorted(base.glob('*2026*/archives/*/*/Quick.json'),reverse=True)
zones=defaultdict(list)
for p in paths:
 try:
  m=json.loads(p.read_text());z=m['ActiveZoneID'];x,y,d=map(int,z.split('.')[1:]);assert d==0 and rows[y][x]=='B'
 except:continue
 zones[z].append((m['Turn'],p))
print('zones', {k:len(v) for k,v in zones.items()})
for z,li in zones.items():
 hit=set()
 for t,p in li:
  if len(hit)>7:break
  try:
   m=json.loads(p.read_text());seed=m.get('WorldSeed',m.get('Seed',p.parents[2].name))
   if seed in hit:continue
   a=read(p.parents[1]);hit.add(seed);sites=[(bp,c)for _,c,bp in entities(a,None) if bp in ('Cistern','Bedroll','SandstoneWall')]
   if sites and any(bp!='SandstoneWall' for bp,c in sites):print(z,t,p.parents[1].relative_to(base),a['cells'][a['pid']],len(sites),[(bp,c)for bp,c in sites if bp!='SandstoneWall'][:5],flush=True)
  except Exception:pass
