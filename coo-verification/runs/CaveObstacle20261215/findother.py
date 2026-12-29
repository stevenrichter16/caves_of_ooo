from coals import *
import glob
from collections import defaultdict
from pathlib import Path
def data(path):
 a=read(path); f=a['field_ref'];pid=a['pid'];x,y=a['cells'][pid];
 carried=[(e,bp)for k,(e,bp,b)in a['entries'].items() if (f(b,'InInventory')==pid or f(b,'Equipped')==pid) and bp in ('Torch','FireMoss','FlintStriker','SalvagedTimber','LampOil')]
 objects=[(e,bp,a['cells'][k]) for k,(e,bp,b) in a['entries'].items() if k in a['cells'] and max(abs(a['cells'][k][0]-x),abs(a['cells'][k][1]-y))<=2 and bp not in ('Grass','Player','Dirt','Sand','Gravel','Floor') ]
 return carried,objects
areas={}
for d in r.parent.glob('*2026121[345]'):
 for q in d.glob('*/*/Quick.json'):
  if 'private-before' in str(q) or 'traveler-' in str(q): continue
  try: m=json.loads(q.read_text())
  except:continue
  z=m.get('ActiveZoneID');key=(z,m.get('Turn'),q.parent.name)
  if z not in ('Overworld.2.6.0','Overworld.0.0.0','Overworld.5.4.2','Overworld.3.6.0','Overworld.1.6.0') or key in areas:continue
  areas[key]=q.parent.parent
print('distinct saves to compare',len(areas))
seen=set()
for k,p in areas.items():
 try: a,b=data(p)
 except:continue
 if (any(x[1]in('Torch','FlintStriker') for x in a) and tuple(a)not in seen):
  print(p.relative_to(r.parent),k[0],k[1],a, b[:5],flush=True);seen.add(tuple(a))
