from fieldhaul import *
import gzip
def available():
 seen=set()
 for d in sorted(r.parent.glob('*2026121[345]'),reverse=True):
  if d==r:continue
  for slot in d.glob('*/*/Quick.sav.gz'):
   if slot.parent.name not in ('9ba2c3d179134acc9f898addede41f94','c864550dcaa84202befdb13ec862055d','d3c56928ecec4cd0a4532b3402867974','c6079358f8fc4e4d83fd8416612932e3','50e670c30b6d48feb82756df64bd1cbc'):continue
   try:
    md=json.loads((slot.parent/'Quick.json').read_text());key=(md['GameID'],md['Turn'],md['ActiveZoneID'])
    if key in seen or not key[2].startswith('Overworld.'):continue
    seen.add(key);raw=gzip.decompress(slot.read_bytes())
    if b'FallenBeam' not in raw or b'Hatchet' not in raw:continue
    a=read(slot.parent.parent);f=a['field_ref'];p=a['pid'];x,y=a['cells'][p];brush=entities(a,'FallenBeam')
    if not brush:continue
    pack=sorted(set(bp for i,bp,b in a['entries'].values() if f(b,'InInventory')==p or f(b,'Equipped')==p))
    if 'Hatchet' not in pack:continue
    near=min((max(abs(x-c[0]),abs(y-c[1])),c)for i,c,b in brush)
    print(str(slot.parent.parent.relative_to(r.parent)),key[1:],(x,y),near,[b for b in pack if any(v in b for v in ('Flint','Torch','Fire','Raw','Grill','Fish','Meat','Flask','Moss','Chaff','Food','Carrot','Fruit','Apple','Herb','Salt'))],flush=True)
   except Exception:pass
if __name__=='__main__':available()
