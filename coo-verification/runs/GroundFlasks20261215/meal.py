from holder import *
src='../WorkshopShift20261213/earned-hoe-at-sumphold'
def check(s):
 a=read(r/s);p=a['pid'];f=a['field_ref']
 res=(a['metadata']['Turn'],a['cells'][p],[(i,bp,f(b,'StackCount')or 1)for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and (b'Cookable' in b or b'Food' in b)])
 print(s,res,flush=True);return res
def baseline(w):
 check(src);start(w,src)
 try:
  n.walk(w,src,67,14,w+'-near');assert check(w+'-near')[1]==(67,14)
  rows=look(w,'Numpad9','fire');capture(w,'before')
  if any('cook' in v for v in rows):
   n.pick(w,rows,'cook');print('open',n.snap(w,'options')[:23],flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':baseline('earlier')
