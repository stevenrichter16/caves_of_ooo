# Narrow a private playtest search only. This doesn't approve a cell or certify the rock.
from game import read,entities,r
import json,collections
samples={}
for p in sorted((r/'..').glob('*2026121[5-7]/*/c6079358f8fc4e4d83fd8416612932e3/Quick.json')):
 if any(x in str(p) for x in ('traveler','verified-','private-before-','HousingRoom20261217')):continue
 info=json.loads(p.read_text())
 name=info['ActiveZoneID']
 if not name.endswith('.0') or name in ('Overworld.10.10.0','Overworld.2.6.0'):continue
 if name in samples and info['Turn']>=samples[name][0]:continue
 samples[name]=info['Turn'],p.parent.parent
for name,(t,src) in sorted(samples.items()):
 a=read(src); e=entities(a,None)
 face={(x,y) for i,(x,y),b in e if b in ('SandstoneWall','StoneWall','Wall')}
 if not face:continue
 free={(x,y) for i,(x,y),b in e if b in ('Grass','Sand','Floor','Dirt','StoneFloor','TepuiStone','PeatBog','BeatingSand')}
 objects={(x,y) for i,(x,y),b in e if b not in ('Grass','Sand','Floor','Dirt','StoneFloor','TepuiStone','PeatBog','BeatingSand','Player')}
 cand=[]
 for x,y in face:
  for dx,dy in [(0,1),(0,-1),(-1,0),(1,0)]:
   def cell(i,j):return x+dy*i+j*dx, y-dx*i+j*dy
   if not all(cell(i,0) in face for i in range(-2,3)):continue
   need={cell(i,j) for i in range(-2,3) for j in range(1,5)}|{cell(0,5)}
   if any(not(1<X<78 and 1<Y<23) for X,Y in need):continue
   cand.append((len(need & objects),len(need-free),cell(0,2),cell(0,4)))
 print(name,t,src.parent.name+'/'+src.name,'stone',len(face),'runs',len(cand),sorted(cand)[:3],'most common',collections.Counter(b for i,c,b in e).most_common(3))
