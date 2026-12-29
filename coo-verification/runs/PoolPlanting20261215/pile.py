from peat import *
w='in-pile'
start(w,'before-bank')
try:
 rows=n.cm(w,'Numpad1','pile');n.pick(w,rows,'everything here')
 rows=n.snap(w,'pile-open');print('opened',rows,flush=True)
 n.pick(w,rows,'reedfrog corpse');rows=n.snap(w,'corpse-menu');print('chosen',rows,flush=True)
 if 'harvest' in ' '.join(rows).lower():
  row(w,rows,'harvest','check')
  n.pick(w,rows,'examine');print('read',capturetext(w,'examined')[:720],flush=True)
 game(w)
 rows=n.cm(w,'Numpad1','pile-2');n.pick(w,rows,'take items');rows=n.snap(w,'take');print('take',rows[-13:],flush=True)
 if 'reedfrog corpse' in ' '.join(rows).lower():n.pick(w,rows,'reedfrog corpse')
 log(w);game(w);n.archive(w,'in-pile-held');profile('in-pile-held')
 pack(w);print('held',[v for v in inventory_rows(w) if 'corpse' in v],flush=True);select(w,'reedfrog corpse');print('items',itemopts(w),flush=True)
 choose(w,'harvest');print(capturetext(w,'held-harvest')[-325:],flush=True)
finally:n.step(w,'quit')
