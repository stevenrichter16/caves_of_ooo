from control import *
w='flintbefore';src='../PackFuel20261215/b-other-spent'
start(w,src)
try:
 pack(w);select(w,'flint striker')
 print('OPTIONS',itemopts(w),flush=True);print(capturetext(w,'pack')[-430:],flush=True);game(w)
 rows=look(w,'D','ground');n.pick(w,rows,'ignite');print('WORLD',n.snap(w,'actions'),flush=True)
 game(w);n.archive(w,w+'-cancel');assert result(w+'-cancel')==result(src)
finally:n.step(w,'quit')
