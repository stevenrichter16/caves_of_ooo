from proof import *
import gzip,shutil,hashlib
def setup(dest,pairs):
 slot=next((r/source).glob('*/Quick.sav.gz'));assert slot.parent.name=='c6079358f8fc4e4d83fd8416612932e3'
 pin=hashlib.sha256(slot.read_bytes()).digest()
 a=read(r/source);s=a['string'];f=a['field_ref'];raw=a['raw'];new=raw
 def fetch(key,kind):
  k,b=next((k,b)for k,(i,bp,b) in a['entries'].items() if i==key and bp==kind)
  assert f(b,'Equipped')==0 and f(b,'StackCount')==1 and k not in a['cells'] and b.startswith(a['mark']('Entity.Begin')+s(key)+s(kind)) and raw.count(b)==1
  return b,f(b,'InInventory')
 def swap(b,i,newid,before,after):
  before=s('InInventory')+struct.pack('<i',before);after=s('InInventory')+struct.pack('<i',after);assert b.count(before)==1
  return b[:4]+s(newid)+b[4+len(s(i)):].replace(before,after)
 for i,bp,t,prop in pairs:
  own,p=fetch(i,bp);other,q=fetch(t,prop);assert p==a['pid'] and q and q!=p
  new=new.replace(own,swap(other,t,i,q,p)).replace(other,swap(own,i,t,p,q))
 assert len(new)==len(raw) and raw!=new
 folder=r/dest/slot.parent.name;folder.mkdir(parents=True,exist_ok=False)
 (folder/slot.name).write_bytes(gzip.compress(new));shutil.copy2(slot.parent/'Quick.json',folder/'Quick.json')
 assert result(source)==result(dest)
 assert hashlib.sha256(slot.read_bytes()).digest()==pin
def packstats(src):
 a=read(r/src);f=a['field_ref']; p=a['pid']
 st=[(i,bp,f(b,'StackCount'),struct.unpack('<f',struct.pack('<i',f(b,'FuelMass')or 0))[0])for k,(i,bp,b) in a['entries'].items() if f(b,'InInventory')==p and bp in ('RawMeat','CookedMeat','Torch','FireMoss','Meat','RoastMeat','CookedMeal')]
 print(src,'STOCK',st,flush=True);return st
if __name__=='__main__':
 setup('supplied',[('15341','Hatchet','15298','Torch'),('2700','WateringGrimoire','9881','RawMeat')]);packstats('supplied')
