from field import *
import gzip
def find():
 seen=set(); spots=[]
 for root in ('../SandTrail20261215','../PackFuel20261215','../WaterFromPack20261214','../LogCache20261215','../GritFooting20261215','../DewStep20261215','../WholeStackReadout20261214','../TallySeedAccount20261214','../LooseFood20261214','../ChoirGround20261215','../TakeOne20261214','../PeatWater20261215','../CampPlacement20261215','../GroundFilmChoices20261215','../CarriedCatch20261215','../SillRepairManuals20261214','../RainCatch20261215','../FireAndWater20261214','../CatchRain20261215','../DrenchDirection20261215','../FieldHarvest20261215','../PackedLoanReturns20261214','../FurnitureAvailability20261214','../ReplantedRain20261215'):
  for f in Path(root).glob('*/*/Quick.json'):
   if 'traveler' in str(f) or 'private-before' in str(f):continue
   j=json.loads(f.read_text());key=(j['ActiveZoneID'],j['Turn'])
   if key in seen:continue
   seen.add(key)
   if 'Overworld.' not in key[0]:continue
   try:
    source=f.parent.parent; a=read(source); x,y=a['cells'][a['pid']]
    for kind in ['Beehive','BerryBush']:
     near=sorted((max(abs(x-X),abs(y-Y)),i,(X,Y)) for i,(X,Y),b in entities(a,kind))
     if near: spots.append((near[0][0],kind,str(source),key,(x,y),near[0][1:]))
   except Exception:pass
 for kind in ['Beehive','BerryBush']:
  for item in sorted(t for t in spots if t[1]==kind)[:5]:print(item)
 print(len(seen),len(spots))
find()
