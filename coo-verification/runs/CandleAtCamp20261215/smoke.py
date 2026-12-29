from devices import *
w='overlap'
start(w,outside)
try:
 goods(outside);rows=look(w,'S','camp')
 n.pick(w,rows,'lay a device here');options=n.snap(w,'choices');print('OPTIONS',options,flush=True)
 if any('hush strip' in e.lower() for e in options):
  n.pick(w,options,'hush strip');watch(w);game(w);n.archive(w,w+'-laid');goods(w+'-laid');summarize(w+'-laid','2737')
  rows=look(w,'S','now');capture(w,'result');game(w)
finally:n.step(w,'quit')
