from visit import *
import time
w='inspect-before-renting';src='../PackedLoanReturns20261214/tally-arrival'
start(w,src)
try:
 a=read(r/src);who=entities(a,'Quartermaster')[0][0];d=approach(w,who);print('desk',who,d,flush=True)
 n.archive(w,'desk-before-reading');rows=n.chat(w,d,'opening');print(rows,flush=True)
 rows=n.choose(w,rows,"what's on the rack",'weapon-terms');print(rows,flush=True)
 if not any('Select response' in l for l in rows): time.sleep(.6);rows=n.snap(w,'weapon-terms-ready')
 print('raw offers',rows,flush=True)
 n.step(w,'tap F1;wait 0.3');seen=n.snap(w,'after-f1');print('F1',seen,flush=True)
 if seen!=rows: n.step(w,'tap Escape;wait 0.24')
 game(w);n.archive(w,'desk-after-reading')
finally:n.step(w,'quit')
