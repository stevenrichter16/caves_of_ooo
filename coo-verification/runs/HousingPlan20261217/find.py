from pathlib import Path
import sys
r=Path(__file__).parent
exec((r/'sellers.py').read_text().split('for k,(name')[0])
import re
print('sill', [raw[m.start()-45:m.end()+45] for m in list(re.finditer(rb'\x04Sill\x00',raw))[:2]])
for mi in re.finditer(rb'(Overworld\.[0-9]+\.[0-9]+\.0)',raw):
 t=mi.group().decode()
 if raw[mi.start()-2:mi.start()-2+len(string(t))*2]!=string(t)*2:continue
 pos=mi.start()-2+len(string(t))*2+28
 sellers=[]
 try:
  for x in range(80):
   for y in range(25):
    count=int_at(pos+3)
    assert 0<=count<256
    for i in range(count):
     k=int_at(pos+7+4*i)
     if k not in entries:continue
     name,bp,body=entries[k]
     if bp in ('Tinker','Merchant','Provisioner','Armorer','Weaponsmith','Scribe','Elder'):
      items=Counter(b for id,b,o in entries.values() if field_ref(o,'InInventory')==k and b in ('CampAwning','CampBench','CampBox','HingedTimberDoor','TimberWallPanel','KnotflaxCord','SalvagedTimber','BaseChest'))
      sellers.append((x,y,bp,dict(items)))
    pos+=7+4*count
  print(t,sellers)
 except (AssertionError,ValueError,struct.error):pass
