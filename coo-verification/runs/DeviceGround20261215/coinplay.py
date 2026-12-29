from coinwalk import *
manifest=[('18085','FrogOil',1),('18086','FrogOil',1),('18087','GoldCoin',2)]
def moneywhere(src):
 a=read(r/src);f=a['field_ref'];p=a['pid'];es=a['entries'];m=a['metadata']
 assert m['ActiveZoneID']=='Overworld.19.7.0'
 k,=[k for k,(i,bp,b) in es.items()if i=='18084' and bp=='WovenBasket']
 pos='pack' if f(es[k][2],'InInventory')==p else a['cells'].get(k)
 z=(m['Turn'],a['cells'][p],m['HPSummary'],f(a['player'],'Drams'),pos,sorted((i,bp,f(b,'StackCount')or 1)for i,bp,b in es.values() if f(b,'InInventory')==k))
 assert not any(bp=='GoldCoin' and f(b,'InInventory')==p for i,bp,b in es.values())
 print(src,z,flush=True);return z
def archivecoins(w,s):
 game(w);n.archive(w,w+'-'+s);return moneywhere(w+'-'+s)
def travelcoins(w):
 start(w,coinbase)
 try:
  assert moneywhere(coinbase)==(5290,(12,17),'6/41',17,(8,3),manifest)
  n.walk(w,coinbase,8,4,w+'-beside');watch(w)
  m=moneywhere(w+'-beside');assert m[4:]==((8,3),manifest)
  rows=look(w,'W','choices');assert any('take basket' in l for l in rows)
  n.step(w,'tap Down;wait 0.25');capture(w,'weigh');n.step(w,'tap Enter;wait 0.4');watch(w)
  z=archivecoins(w,'picked');assert z[3:]==(17,'pack',manifest)
 finally:n.step(w,'quit')
def collect(w,src):
 start(w,src)
 try:
  z=moneywhere(src);assert z[3:]==(17,'pack',manifest)
  inspect(w,'before');select(w,'gold coin')
  text=capturetext(w,'collect');print('collection menu',text[-428:],flush=True)
  assert 'Collect 10 drams' in text
  n.step(w,'tap Escape;wait 0.25');game(w)
  assert archivecoins(w,'cancel')==z
  pack(w)
  if not any(x.strip().startswith('gold coin') for x in inventory_rows(w)):
   select(w,'woven basket');chooseitem(w,'Expand contents')
  select(w,'gold coin');n.step(w,'tap Enter;wait 0.27');watch(w)
  print('claimed',capturetext(w,'claimed')[-430:],flush=True)
  z2=archivecoins(w,'collected');assert z2[3:]==(27,'pack',manifest[:2])
 finally:n.step(w,'quit')
def revisitcoins(w,src):
 start(w,src)
 try:
  z=archivecoins(w,'returned');assert z==moneywhere(src) and z[3:]==(27,'pack',manifest[:2])
  inspect(w,'remain');assert not any('gold coin' in x for x in inventory_rows(w))
 finally:n.step(w,'quit')
def groundcoins(w,src):
 start(w,src)
 try:
  z=moneywhere(src);assert z[3:]==(17,(8,3),manifest)
  rows=look(w,'W','choices');n.pick(w,rows,'open');print(capturetext(w,'start')[:470],flush=True)
  raw=n.snap(w,'goods');print(raw[:26]);n.pick(w,raw,'gold coin');watch(w);z2=archivecoins(w,'taken')
  assert z2[3:]==(27,(8,3),manifest[:2])
 finally:n.step(w,'quit')
if __name__=='__main__':
 import sys
 f=sys.argv[1]; args=sys.argv[2:];globals()[f](*args)
