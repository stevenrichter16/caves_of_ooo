from eat import *
w='use-the-named-pantry';start(w,'../ItemFirstStow20261214/pantry-continued')
try:
 select_stored(w,'wooden chest');rows=n.snap(w,'choice');print(rows[-10:],flush=True)
 capture(w,'food-action');n.step(w,'tap Enter;wait 0.65')
 s=state(w);print(s[:270], [x for x in s.splitlines() if x.startswith(('inventory pane=','rows:'))],flush=True)
 assert 'input=InventoryOpen' in s
 capture(w,'selection-after-one-portion');game(w);print(details(snap_save(w,'pantry-eaten')),flush=True)
finally:n.step(w,'quit')
