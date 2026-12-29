from lightcheck import *
w='clear-load'
start(w,src)
try:
 facts(src);pack(w);select(w,'dried meat');print(itemopts(w));choose(w,'drop');n.step(w,'tap Enter;wait 0.26');show(w,'how-many');watch(w)
 if 'input=Normal\n' not in state(w):print(state(w)[:290])
 if 'input=Normal\n' in state(w):
  save(w,'room');print(n.cm(w,'Period','loose'))
finally:n.step(w,'quit')
