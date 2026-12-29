from operation import *
src='../PackFuel20261215/b-other-spent'
def stock(src):
 a=read(r/src);f=a['field_ref'];p=a['pid']
 print('FIELD',src,a['metadata']['Turn'],a['cells'][p],[(i,bp,a['cells'].get(k),f(b,'HP'),f(b,'StackCount')or 1)for k,(i,bp,b) in a['entries'].items() if i in ('2120','2121','2116') or bp=='WildBerries' and f(b,'InInventory')==p],flush=True)
def visit(w,ident):
 start(w,src)
 try:
  d=approach(w,ident);watch(w);n.archive(w,w+'-near');stock(w+'-near')
  rows=look(w,d,'first');a=rows.index('break');moves=sum(len(t)==1 for t in rows[:a])-1
  print('CHOICES',rows[:30],moves,flush=True)
  for j in range(moves):n.step(w,'tap Down;wait 0.12')
  capture(w,'break-row');print('HIGHLIGHT',n.snap(w,'highlight')[-6:],flush=True);game(w);n.archive(w,w+'-cancel');stock(w+'-cancel')
  rows=look(w,d,'again')
  if ident=='2116':
   n.pick(w,rows,'harvest');watch(w);game(w)
  else:
   for j in range(30):
    if 'break' not in rows:print('END',rows[:18],flush=True);game(w);break
    n.pick(w,rows,'break');game(w);rows=n.cm(w,d,'strike'+str(j))
   watch(w)
  n.archive(w,w+'-result');stock(w+'-result')
 finally:n.step(w,'quit')
def follow(w,src):
 start(w,src)
 try:
  watch(w);n.archive(w,w+'-return');stock(w+'-return')
 finally:n.step(w,'quit')
if __name__=='__main__':
 visit('crate','2120')
 follow('crate-reload','crate-result')
 visit('berries','2116')
 follow('berries-reload','berries-result')
