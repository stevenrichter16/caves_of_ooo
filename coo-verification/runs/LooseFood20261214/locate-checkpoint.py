from pathlib import Path
import gzip,re
r=Path.home()/'coo-verification/runs'
keywords=['CinderholdForgeReader','Gantr','SillHearth','PoolReadoutBrew','SecondBowl','Kitchen','PerchField','WardOil','TallySeed','SillRepair','Hearthbulb','FieldMeal','CinderholdSieve','CampGarden','AllotmentCord','Trade','BrineTonic','SillWatch','VillageRepairNews','TakeOne']
for d in r.iterdir():
 if not any(k in d.name for k in keywords):continue
 ps=[p for p in sorted(d.glob('*/*/Quick.sav.gz')) if 'traveler' not in str(p).lower() and 'private-before' not in str(p)]
 if not ps:ps=list(d.glob('archives/*/*/Quick.sav.gz'))
 for p in [*ps[:1],*ps[len(ps)//2:len(ps)//2+1],*ps[-1:]]:
  raw=gzip.decompress(p.read_bytes()); hits=[word for word in [b'\x01\x09EmberFruit',b'\x01\x09FieldMeal',b'\x01\x04Form\x01\x04Food'] if word in raw]
  if hits:print(p.parent.parent, hits)
