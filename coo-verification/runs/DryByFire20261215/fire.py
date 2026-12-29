from air import *
import struct
near='../AwningDrying20261201/near-flame'
beside='../AwningDrying20261201/beside-campfire'
high='../AirOutFromPack20261215/proof-one'
low='../AirOutFromPack20261215/proof-three'
torch='5af19e50c1904d1bae18f0978a67e61a'
def obs(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid']
 def q(b,key):
  v=f(b,key);return round(struct.unpack('<f',struct.pack('<i',v))[0],4) if v is not None else None
 k,b=next((k,b) for k,(i,bp,b) in a['entries'].items() if i==torch)
 d=(a['metadata']['Turn'],q(b,'Moisture'),q(b,'FuelMass'),f(b,'InInventory')==pid,a['cells'][pid],a['cells'].get(k),a['metadata']['HPSummary'],a['metadata']['ActiveZoneID'],q(b,'Temperature'))
 print('receipt',src,d,flush=True);return d
def inspect(w):
 pack(w);select(w,'torch');print('pack',itemopts(w),flush=True)
 choose(w,'examine');n.step(w,'tap Enter;wait 0.22');print('reader',capturetext(w,'reader')[:351],flush=True);game(w)
def loose(w,attempt=True):
 rows=n.cm(w,'Numpad5','ground');print('loose',rows[:30],flush=True);capturetext(w,'loose')
 if attempt and any('light torch' in x.lower() for x in rows):
  n.pick(w,rows,'light torch');print('attempt',state(w)[:454]);game(w)
def survey(w):
 start(w,near)
 try:
  obs(near);inspect(w);pack(w);select(w,'torch');choose(w,'Drop');n.step(w,'tap Enter;wait 0.35');game(w);n.archive(w,w+'-before');obs(w+'-before');loose(w);game(w)
  n.archive(w,w+'-after');obs(w+'-after')
 finally:n.step(w,'quit')
def close(w):
 start(w,near)
 try:
  n.step(w,'tap A;wait 0.3');print('moved',state(w)[:177]);rows=n.cm(w,'A','fire');print('fire',rows[:36],flush=True);game(w);pack(w);select(w,'torch');print('pack near fire',itemopts(w));capturetext(w,'packed')
 finally:n.step(w,'quit')
if __name__=='__main__':
 survey('old');close('old-near')
