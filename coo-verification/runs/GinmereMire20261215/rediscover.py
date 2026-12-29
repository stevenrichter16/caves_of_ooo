from seedbaseline import *
w='find-fire'
start(w,'seed-fire-after')
try:
 inspect('seed-fire-after')
 rows=look(w,'Period','top')
 n.pick(w,rows,'everything here');opts=n.snap(w,'ground');print('all',opts[:25],flush=True)
 if any('campfire' in v.lower() for v in opts):
  n.pick(w,opts,'campfire');print('fire',capturetext(w,'rest')[:485],flush=True)
 game(w);n.archive(w,w+'-kept');inspect(w+'-kept')
finally:n.step(w,'quit')
