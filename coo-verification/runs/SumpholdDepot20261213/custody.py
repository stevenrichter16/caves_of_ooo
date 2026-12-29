from pathlib import Path
import sys,json
r=Path(__file__).resolve().parent
def inspect(src):
 d={};sys.argv=['',str(r/src)];exec((r/'walk.py').read_text().split('from collections import deque')[0],d)
 e=d['entries'];f=d['field_ref'];c=d['cells'];p=d['pid'];m=d['metadata']
 keep=[]
 for idx,(i,b,raw) in e.items():
  xy=c.get(idx);holder=f(raw,'InInventory')
  if b=='Player' and idx!=p:continue
  ground=xy and max(abs(xy[0]-34),abs(xy[1]-12))<4
  if (b in ('SumpsievePad','SumpsieveCrop','SumpsieveSeed','LiquidFlask','WoodenHoe','Torch','CampStill','SalvagedTimber','SoddenFieldDressing','CampBox','CampBoxKit','KnotflaxCord') and (ground or holder==p or b=='SumpsievePad')) or idx==p:
   def val(k):return f(raw,k)
   record=dict(id=i,kind=b)
   if xy:record['cell']=xy
   if holder in e:record['holder']=e[holder][0]
   for k in ('StackCount','Volume','MoistureTicks','GrowthStage','TicksInStage','Drams'):
    if val(k)!=None:record[k]=val(k)
   if 'Volume' in record:
    token=d['string']('LiquidId'); off=raw.find(token)+len(token)
    if raw[off]==1:record['liquid']=raw[off+2:off+2+raw[off+1]].decode('utf-8',errors='replace')
   keep.append(record)
 return {'tick':m['Turn'],'zone':m['ActiveZoneID'],'cell':c[p],'hp':m['HPSummary'],'actorsAndItems':keep}
if __name__=='__main__': print(json.dumps(inspect(sys.argv[1]),indent=2))
