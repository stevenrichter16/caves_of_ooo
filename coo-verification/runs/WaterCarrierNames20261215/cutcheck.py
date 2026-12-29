from beampull import *
old='../BrushFuel20261215/'
beside=old+'beam-check-beside'
def check(src):
 a=read(r/src);f=a['field_ref'];p=a['pid'];es=a['entries'];metadata=a['metadata']
 assert metadata['ActiveZoneID']=='Overworld.2.6.0'
 beams=[(i,a['cells'].get(k),f(b,'Dragger')==p) for k,(i,bp,b)in es.items() if i=='7181' and bp=='FallenBeam']
 trees=[(i,a['cells'].get(k))for k,(i,bp,b)in es.items() if i=='4898' and bp=='Tree']
 stuff=sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in es.values() if f(b,'InInventory')==p and bp in ('Hatchet','SalvagedTimber'))
 assert ('15341','Hatchet',1) in stuff and trees==[('4898',(29,2))], (trees,stuff)
 x=metadata['Turn'],a['cells'][p],beams,sum(u for i,bp,u in stuff if bp=='SalvagedTimber'),stuff,metadata['HPSummary']
 print('CHECK',src,x,flush=True)
 return x
def save(w,tag):
 game(w);n.archive(w,w+'-'+tag);return check(w+'-'+tag)
def cut(w,bytool):
 start(w,beside)
 try:
  startcheck=check(beside)
  assert startcheck[:4]==(3610,(28,2),[('7181',(28,1),False)],1)
  if not bytool:
   rows=look(w,'W','compare')
   assert 'haul' in rows
   row(w,rows,'cut up beam','keep-or-cut')
   game(w);assert save(w,'cancel')==startcheck
   rows=look(w,'W','return');n.pick(w,rows,'cut up beam')
  else:
   pack(w);select(w,'hatchet');print('Pack choices',itemopts(w),flush=True)
   choose(w,'cut fallen beam');print(capturetext(w,'choose-beam')[-490:]);n.step(w,'tap Enter;wait 0.5')
  watch(w);game(w);capture(w,'cleared')
  out=save(w,'after')
  assert out[:4]==(3620,(28,2),[],3),out
  rows=look(w,'W','empty');assert not any('cut up beam' in x for x in rows)
  game(w);rows=look(w,'D','still-tree');assert any('timber (3)' in s for s in rows)
 finally:n.step(w,'quit')
def kept(w):
 src=old+'beam-haul-held'
 start(w,src)
 try:
  base=check(src);rows=look(w,'W','held')
  row(w,rows,'cut up beam','release-first');game(w)
  pack(w);select(w,'hatchet');opts=itemopts(w);print(opts);assert not any('cut fallen beam' in s.lower() for s in opts)
  assert save(w,'retained')==base
  rows=look(w,'W','held-now');n.pick(w,rows,'let go');watch(w);game(w)
  rows=look(w,'W','free');assert 'haul' in rows
  n.pick(w,rows,'cut up beam');watch(w);assert save(w,'after')[:4]==(3620,(28,2),[],3)
 finally:n.step(w,'quit')
def again(w,src):
 start(w,src)
 try:
  assert save(w,'verified')==check(src)
  rows=look(w,'W','open-path');game(w)
  n.step(w,'tap W;wait 0.35');watch(w);game(w)
  capture(w,'standing-there')
  assert save(w,'walked')[:4]==(3630,(28,1),[],3)
 finally:n.step(w,'quit')
if __name__=='__main__':
 import sys
 group=sys.argv[1]
 if group=='cut':cut(sys.argv[2],False)
 if group=='pack':cut(sys.argv[2],True)
 if group=='kept':kept(sys.argv[2])
 if group=='again':again(sys.argv[2],sys.argv[3])
