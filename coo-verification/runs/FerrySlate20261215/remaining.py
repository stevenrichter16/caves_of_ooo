from heat_proof import *
w='spent-south'
start(w,'south-out')
try:
 look(w,'S','other-fire');game(w);watch(w);n.archive(w,'check-south');cold=fr('check-south')
 assert len(cold)==2 and cold[0][3]==0
 rows=look(w,'D','out');n.pick(w,rows,'ignite');opts=n.snap(w,'available')
 print('remaining sources',opts,flush=True)
 assert opts.count('light coals')==2 and 'campfire' not in opts and 'flint striker' in opts and 'fire-moss' in opts
 n.pick(w,opts,'fire-moss');watch(w);game(w)
 n.archive(w,'paid-alone');paid=fr('paid-alone')
 assert next(x[4] for x in paid if x[0]=='2738')>400
 print('OK no-other-flame')
finally:n.step(w,'quit')
