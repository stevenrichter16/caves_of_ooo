from ground import *
import struct
base='../PackFuel20261215/a-resin-saved'
def fr(src,near=2):
 a=read(r/src);f=a['field_ref'];pid=a['pid'];px,py=a['cells'][pid]
 def value(b,k):
  raw=f(b,k)
  return round(struct.unpack('<f',struct.pack('<i',raw))[0],3) if raw!=None else None
 camp=[(i,bp,(x,y),value(b,'FuelMass'),value(b,'Temperature'),b'WetEffect' in b,value(b,'Moisture'),b'BurningEffect' in b)for k,(i,bp,b)in a['entries'].items()if bp in ('FieldCampfire','Campfire','CampHearth','Torch') and k in a['cells'] for x,y in [a['cells'][k]] if max(abs(x-px),abs(y-py))<=near]
 stuff=[(i,bp,f(b,'StackCount') or f(b,'Strikes') or f(b,'Volume') or 0)for i,bp,b in a['entries'].values()if f(b,'InInventory')==pid and (bp in ('FireMoss','FlintStriker','Torch','SalvagedTimber')or (bp=='LiquidFlask' and b'water' in b and f(b,'Volume')))]
 print(src,pose(src,False),camp,stuff,flush=True)
 return camp
if __name__=='__main__':
 for file in ['../WorldWater20261214/'+i for i in ('post-direct-done','doused-again-saved','post-one-done','post-direct-cancel','post-reload-continued')]+[base,'../PackFuel20261215/b-other-spent','../PackFuel20261215/again-cold']:
  try:fr(file)
  except Exception as ex:print(str(ex)[:97])
