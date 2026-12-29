from field import *
import collections
seen=set()
for d in sorted(r.parent.iterdir(),reverse=True):
 if not d.is_dir() or not re.search('Perch|Salt|Catch|Sella|WardOil|Cook|Quarry|Stump|Gantry|Tine|RimeBlade|Cinder|CampGarden|Sill|Pith|SecondBowl|Shoal|Pond|Mira|Harvest|Recipe|Fish|Morrow|Bank|Cold|Bowl|Sumphold|Clay|Ferry|Weir|Night',d.name):continue
 for f in d.glob('*/*/Quick.json'):
  if f.parent.name not in {'9ba2c3d179134acc9f898addede41f94','c864550dcaa84202befdb13ec862055d','d3c56928ecec4cd0a4532b3402867974','c6079358f8fc4e4d83fd841661293e3','50e670c30b6d48feb82756df64bd1cbc'}:continue
  if 'private-before-' in f.parent.parent.name:continue
  try:
   meta=json.loads(f.read_text());k=(f.parent.name,meta['Turn'],(f.parent/'Quick.sav.gz').stat().st_size)
   if k in seen:continue
   seen.add(k)
   a=read(f.parent.parent);p=a['pid'];field=a['field_ref']
   inv=[(i,bp,field(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if field(b,'InInventory')==p and bp in ['LakePerch','CutlassPerch','PaleSalt','GlacierSalt','SaltCuredPerch']]
   if inv:print(d.name+'/'+f.parent.parent.name,meta['Turn'],a['cells'][p],meta['ActiveZoneID'],' '.join(bp+'x'+str(am) for i,bp,am in inv),flush=True)
  except Exception:pass
