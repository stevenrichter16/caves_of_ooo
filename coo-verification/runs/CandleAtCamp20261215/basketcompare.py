from grove import *
def checkstock(src):
 a=read(r/src);es=a['entries'];p=a['pid'];f=a['field_ref'];meta=a['metadata']
 assert meta['ActiveZoneID']=='Overworld.2.6.0'
 def goods(k):return sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in es.values()if f(b,'InInventory')==k)
 x=(meta['Turn'],a['cells'][p],[(i,a['cells'][k],goods(k))for k,(i,bp,b)in es.items()if k in a['cells']and bp=='WovenBasket'],[x for x in goods(p)if x[1]=='MendleafSprig'])
 print('stock',src,x,flush=True);return x
def other(w):
 src='result-reloaded'
 start(w,src)
 try:
  assert checkstock(src)[:2]==(3710,(20,3))
  n.walk(w,src,1,21,w+'-beside');watch(w);checkstock(w+'-beside')
  rows=look(w,'S','other');n.pick(w,rows,'open');print('other',capturetext(w,'contents')[:410],flush=True);game(w)
  pack(w);select(w,'mendleaf sprig');print('loose basket',itemopts(w));game(w)
 finally:n.step(w,'quit')
def transfer(w):
 src='basket-check-beside'
 start(w,src)
 try:
  assert checkstock(src)[:2]==(3930,(42,19))
  pack(w);select(w,'mendleaf sprig');choose(w,'put in woven basket southeast');n.step(w,'tap Enter;wait 0.4');watch(w);game(w)
  n.archive(w,w+'-stored');x=checkstock(w+'-stored')
  rows=look(w,'Numpad3','loaded');n.pick(w,rows,'open');print(capturetext(w,'sprigs')[:344],flush=True);game(w)
 finally:n.step(w,'quit')
def returned(w):
 src='bag-leaves-stored'
 start(w,src)
 try:
  rows=look(w,'Numpad3','persisted');n.pick(w,rows,'open');print(capturetext(w,'full')[:428]);game(w)
  n.archive(w,w+'-checked');assert checkstock(w+'-checked')==checkstock(src)
 finally:n.step(w,'quit')
if __name__=='__main__':
 transfer('bag-leaves');returned('bag-visit');other('wild-basket')
