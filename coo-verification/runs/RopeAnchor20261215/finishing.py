from fires import *
def check_items(w,items):
 for item in items:
  pack(w)
  print('matching', [x.strip() for x in inventory_rows(w) if item in x.lower()][:7],flush=True)
  if not any(x.strip().lower().startswith(item)for x in inventory_rows(w)):game(w);continue
  select(w,item);print('item',item,itemopts(w),flush=True);capture(w,'held-'+item.replace(' ','-'));game(w)
def finish():
 w='lit-draw';start(w,'south-hot')
 try:
  rows=look(w,'S','hot');capture(w,'working');n.pick(w,rows,'condense water');choices=n.snap(w,'dest');row(w,choices,'Garden water','choice');n.step(w,'tap Enter;wait 0.26');game(w);watch(w);n.archive(w,w+'-paid');summary(w+'-paid')
  n.step(w,'tap A;wait 0.25');watch(w);look(w,'Numpad3','beside');game(w)
 finally:n.step(w,'quit')
 w='lit-return';start(w,'lit-draw-paid')
 try:
  rows=look(w,'S','kept');capture(w,'kept-fire');game(w)
  check_items(w,['salvaged timber','pitchpod resin','flint striker','torch'])
 finally:n.step(w,'quit')
if __name__=='__main__':finish()
