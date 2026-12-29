from inventoryfuel import *
w='try-box'
start(w,south)
try:
 n.walk(w,south,41,9,'between')
 watch(w);right=look(w,'D','east');game(w);left=look(w,'A','west')
 if any('store' in l.lower() for l in left):
  n.pick(w,left,'store');print(n.snap(w,'store')[:32],flush=True)
 game(w);pack(w);select(w,'salvaged timber');print(itemopts(w),flush=True)
finally:n.step(w,'quit')
