from browse import *
w='at-the-meat';src='../TakeOne20261214/complete-floor-eaten'
a=read(r/src);item=next((k,i,b) for k,(i,bp,b) in a['entries'].items() if bp=='DriedMeat' and i=='2707')
assert a['cells'][item[0]]==a['cells'][a['pid']]
start(w,src)
try:
 q=n.cm(w,'Numpad5','underfoot')
 if not q[0].lower().startswith('you see dried meat') and not q[0].lower().startswith('you see a dried meat'):
  n.pick(w,q,'everything here');q=n.snap(w,'pile');n.pick(w,q,'dried meat');q=n.snap(w,'meat')
 print('Food on the ground',q,flush=True)
 capture(w,'ground-food-options')
 print('Eat appears',any(x.lower()=='eat' for x in q),flush=True)
finally:n.step(w,'quit')
