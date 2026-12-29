from prev import *
w='other';start(w,'../CarriedCatch20261215/land-kept')
try:
 pack(w);select(w,'lake perch');print(itemopts(w));choose(w,'cook this stack');print(capturetext(w,'cook')[-350:]);choose(w,'salt perch');print(capturetext(w,'salt')[-295:]);game(w)
finally:n.step(w,'quit')
