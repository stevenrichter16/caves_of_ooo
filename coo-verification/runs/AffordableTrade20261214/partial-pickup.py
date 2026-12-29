from store import *
w='two-meals';start(w,'../PickupWeight20261201/exact-fit-continued')
try:
 pack(w);print('inventory',inventory_rows(w),flush=True);select(w,'dried meat');labels=n.snap(w,'meat-menu');print('choices',labels[-16:],flush=True)
 n.cmd(r/'play.py','pick',w,'Drop');n.step(w,'wait .1;tap A;wait .1;tap Enter;wait .25');print('after drop',state(w).splitlines()[:2],flush=True);game(w);n.archive(w,'meals-on-ground')
 n.step(w,'tap G;wait .23');q=n.snap(w,'pile');print('pile',q,flush=True)
 if not any('fire clay' in s.lower() for s in q):
  n.step(w,'tap Escape;wait .2;tap Comma;wait .2');q=n.snap(w,'pile-second');print(q,flush=True)
 print(state(w)[:700],flush=True)
finally:n.step(w,'quit')
