from heat_proof import *
w='no-other-flame'
start(w,base)
try:
 n.step(w,'rep 16 Period;wait 0.42');watch(w);n.archive(w,'south-out');cold=fr('south-out')
 assert len(cold)==2 and all(c[4]<150 for c in cold)
 rows=look(w,'D','out');n.pick(w,rows,'ignite');opts=n.snap(w,'available')
 print('remaining sources',opts,flush=True)
 assert opts.count('light coals')==2 and 'campfire' not in opts and 'flint striker' in opts and 'fire-moss' in opts
 n.pick(w,opts,'fire-moss');watch(w);game(w)
 n.archive(w,'moss-alone');paid=fr('moss-alone')
 assert next(x[4] for x in paid if x[0]=='2738')>400
 print('OK no-other-flame')
finally:n.step(w,'quit')
