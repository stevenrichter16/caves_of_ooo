from browse import *
lit='../BurningCartCooking20261127/archives/LitBeforeCook'
cold='../BurningCartCooking20261127/archives/AtCart'
hearth='../SillHearthField20261127/archives/LitOwnedHearth'
def aim(w,d):
 rows=n.cm(w,d,'surface')
 print('C',rows,flush=True)
 if any('overturned cart'==l for l in rows):
  n.pick(w,rows,'overturned cart');rows=n.snap(w,'cart');print('target',rows,flush=True)
 capture(w,'world')
 if any('pour' in l.lower() and '>>' in l for l in rows):
  n.pick(w,rows,'pour');print('pour',n.snap(w,'pour-options'),flush=True)
 game(w)
def probe(w,src,d):
 start(w,src)
 try:
  aim(w,d)
  pack(w);print('items',inventory_rows(w),flush=True)
  select(w,'liquid flask');print('flask',n.snap(w,'flask'),flush=True)
  print('menu', [s[:1200] for s in state(w).splitlines() if 'item menu' in s],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':probe('lit0',lit,'D')
