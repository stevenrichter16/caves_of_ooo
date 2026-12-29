from basketcompare import *
before='../CompostRow20261215/bag-visit-checked'
wild='../CompostRow20261215/wild-basket-beside'
earned=[('15344','MendleafSprig',2),('7134','Honeycomb',1)]
def readload(src,ident='7132'):
 a=read(r/src);p=a['pid'];f=a['field_ref'];es=a['entries'];m=a['metadata']
 assert m['ActiveZoneID']=='Overworld.2.6.0'
 def goods(k):
  return sorted((i,bp,f(b,'StackCount')or 1)for i,bp,b in es.values() if f(b,'InInventory')==k)
 k,= [k for k,(i,bp,b)in es.items()if i==ident and bp=='WovenBasket']
 h=f(es[k][2],'InInventory')
 assert (k in a['cells']) != (h==p)
 caches=[(k,goods(k)) for k,(i,bp,b)in es.items()if i=='morrowfast-dry-goods:cache']
 assert len(caches)==1 and caches[0][1]==[('morrowfast-dry-goods:parcel','Sack',1)] and a['cells'][caches[0][0]]==(67,12)
 z=(m['Turn'],a['cells'][p],'pack' if h==p else a['cells'][k],goods(k),[e for e in goods(p)if e[1]in('GoldCoin','WovenBasket','MendleafSprig','Honeycomb')],f(a['player'],'Drams'))
 print(src,z,flush=True);return z
def receipt(w,s,ident='7132'):
 game(w);n.archive(w,w+'-'+s);return readload(w+'-'+s,ident)
def chooseitem(w,label):
 choose(w,label);n.step(w,'tap Enter;wait 0.35');watch(w)
def inspect(w,name):
 pack(w);print('ledger',inventory_rows(w),flush=True)
 select(w,'woven basket');print('entry',state(w)[:450],flush=True)
 if 'item menu ' in state(w):
  print('menu',itemopts(w),flush=True)
  op=next((v for v in itemopts(w)if 'expand' in v.lower() or 'open' in v.lower() or 'view contents' in v.lower()),None)
  if op:chooseitem(w,op)
 print('expanded',inventory_rows(w),flush=True);capture(w,name)
def carry(w):
 start(w,before)
 try:
  assert readload(before)[:4]==(3930,(42,19),(43,20),earned)
  rows=look(w,'Numpad3','loaded');assert 'open' in rows and any('take basket' in t for t in rows)
  game(w);assert receipt(w,'cancel')==readload(before)
  rows=look(w,'Numpad3','take-basket');n.pick(w,rows,'take basket');watch(w)
  z=receipt(w,'picked');assert z[:4]==(3940,(42,19),'pack',earned)
  n.step(w,'tap A;wait 0.24');watch(w)
  z=receipt(w,'walked');assert z[:4]==(3950,(41,19),'pack',earned)
  inspect(w,'opened');game(w)
 finally:n.step(w,'quit')
def recover(w,src):
 start(w,src)
 try:
  assert receipt(w,'continued')==readload(src)
  pack(w);select(w,'woven basket');print(itemopts(w),flush=True);chooseitem(w,'drop');game(w)
  z=receipt(w,'dropped');assert z[2]==z[1] and z[3]==earned
  n.step(w,'tap G;wait 0.36');watch(w)
  z=receipt(w,'recovered');assert z[2]=='pack' and z[3]==earned
  inspect(w,'recovered-open')
 finally:n.step(w,'quit')
def alternative(w):
 start(w,before)
 try:
  rows=look(w,'Numpad3','leave');n.pick(w,rows,'open');print(capturetext(w,'contents')[:350],flush=True)
  n.step(w,'tap Enter;wait 0.26');watch(w)
  z=receipt(w,'just-honey');assert z[2:4]==((43,20),[earned[0]]) and earned[1]in z[4]
 finally:n.step(w,'quit')
def loose(w):
 start(w,wild)
 try:
  z=readload(wild,'7178');assert z[:3]==(3900,(1,21),(1,22))
  n.step(w,'tap S;wait 0.26;tap G;wait 0.32');watch(w)
  y=receipt(w,'pickup','7178');assert y[2]=='pack' and y[3]==z[3]
  inspect(w,'brine-and-honeycomb')
 finally:n.step(w,'quit')
if __name__=='__main__':
 import sys
 f=sys.argv[1];args=sys.argv[2:];globals()[f](*args)
