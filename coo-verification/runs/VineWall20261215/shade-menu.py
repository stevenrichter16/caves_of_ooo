from shadeplay import *
w='wall-choice'
start(w,'old-wall-leg3')
try:
 t=pose('old-wall-leg3')
 rows=look(w,'Numpad9','menu');assert cue in rows
 capture(w,'shade-next-to-roll');game(w)
 n.step(w,'tap W;wait 0.33');watch(w)
 if 'at=60,3 ' in state(w):
  rows=look(w,'Period','sleep');print('sleep',rows[:18],flush=True);game(w)
finally:n.step(w,'quit')
