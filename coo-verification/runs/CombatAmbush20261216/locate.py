import sys,gzip,json
from pathlib import Path
d=Path(__file__).resolve().parent
sys.path.insert(0,str(d.parent/'CombatProtection20261216'))
from field import read,entities
seen=set();n=0;matches=[]
for f in sorted(d.parent.glob('*2026121[456]/*/*/Quick.json')):
 if any(t in str(f).lower() for t in ['traveler','backup','before-','resaved','d7b0103b7d1e435eb34962bece31b0bb']):continue
 try:
  j=json.loads(f.read_text());z=j['ActiveZoneID']
  if z.split('.')[-1] in ('0','-1'):continue
  key=(f.parent.name,z)
  if key in seen:continue
  seen.add(key);n+=1
  if b'Glowmaw' not in gzip.open(f.with_name('Quick.sav.gz'),'rb').read():continue
  a=read(f.parents[1]);ls=entities(a,'Glowmaw')
  if ls:matches.append((str(f.parents[1].relative_to(d.parent)),z,a['cells'][a['pid']],ls))
 except Exception as e:print(str(e)[:100],file=sys.stderr)
print(len(matches),'active floors with a glowmaw of',n,'unique cave saves scanned');print(*matches[:8],sep='\n')
(d/'glow-checkpoints.json').write_text(json.dumps(matches))
