from fieldread import *
def inline(w,src,known=0):
 start(w,src)
 try:
  before=doc(src,'2731',known);pack(w)
  print('BOX',[(n,l)for n,l in enumerate(inventory_rows(w)) if 'box' in l or 'tally' in l],flush=True)
  select(w,'camp box')
  if 'item menu ' in state(w):
   opts=itemopts(w);print('BOXMENU',opts,flush=True)
   op=next((v for v in opts if 'expand' in v.lower() or 'open' in v.lower() or 'view contents' in v.lower()),None)
   if op:choose(w,op);go(w,'tap Enter')
  print('CHILD',[(n,l)for n,l in enumerate(inventory_rows(w)) if 'box' in l or 'tally' in l],flush=True)
  select(w,"drover's tally");print('ACTIONS',state(w)[:290],flush=True)
  t=capturetext(w,'actions');print('ACTIONS',t[-370:],flush=True);assert 'Read' in t
  t=show(w,'tap Enter','opened');assert title in t
  t=show(w,'tap Escape','returned');assert 'input=InventoryOpen' in state(w)
  game(w);n.archive(w,w+'-after');after=doc(w+'-after','2731',1)
  assert before[:4]+before[5:]==after[:4]+after[5:]
 finally:n.step(w,'quit')
def ground(w):
 start(w,near)
 try:
  src=doc(near,(18,18),0,4340);a=look(w,'A','ground');n.pick(w,a,'read');t=capturetext(w,'reading');print(t[:200],flush=True)
  assert title in t;game(w);n.archive(w,w+'-after');doc(w+'-after',(18,18),1,4340)
 finally:n.step(w,'quit')
if __name__=='__main__':ground('by-grass');inline('inside','walk-picked')
