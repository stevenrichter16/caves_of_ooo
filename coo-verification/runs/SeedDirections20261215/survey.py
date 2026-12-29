from drawer import *
w='look'
start(w,src)
try:
 rows=n.cm(w,'S','standing')
 print(rows,flush=True)
 if any('manage fitting' in x for x in rows):
  n.pick(w,rows,'manage fitting');print(n.snap(w,'manage'),flush=True)
 game(w);pack(w);print(inventory_rows(w),flush=True)
finally:n.step(w,'quit')
