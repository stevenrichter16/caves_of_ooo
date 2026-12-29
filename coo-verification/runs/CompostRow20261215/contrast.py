from vine import *
for w,src in [('burn-cost','lit-vines-wait3'),('opened','second-cut-saved')]:
 start(w,src)
 try:
  if w=='burn-cost':
   n.step(w,'tap F2;wait 0.23');print('fire status',capturetext(w,'spread')[-560:])
  else:
   rows=look(w,'D','cleared')
   assert not any('cut back vine wall east' in t.lower() for t in rows)
   capture(w,'underneath')
   game(w);n.step(w,'tap D;wait 0.35');watch(w);assert 'at=58,17 'in state(w)
   rows=look(w,'Numpad3','cache')
   capture(w,'within-reach')
 finally:n.step(w,'quit')
