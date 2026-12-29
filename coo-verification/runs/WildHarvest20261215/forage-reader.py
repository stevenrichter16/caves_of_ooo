from dewplay import *
for w,src,key,what in [('berries-facts','nearberries-beside','Numpad7','wild berries'),('comb-facts','nearhive-beside','Numpad3','honeycomb')]:
 start(w,src)
 try:
  rows=look(w,key,'forecast');print('initial',state(w).splitlines()[2][:330],flush=True)
  n.step(w,'tap F1;wait 0.3');print('detail',n.snap(w,'F1')[:24],flush=True)
  game(w);rows=look(w,key,'fresh');n.pick(w,rows,'harvest');watch(w);game(w)
  pack(w);select(w,what);print('pack',what,itemopts(w)[:10],flush=True)
 except Exception:
  import traceback;traceback.print_exc()
 finally:n.step(w,'quit')
