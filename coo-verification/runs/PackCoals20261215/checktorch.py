from control import *
w='torchpack'
start(w,'supplied')
try:
 pack(w)
 select(w,'torch')
 print('ITEM',itemopts(w),flush=True)
 choose(w,'ablaze')
 print(capturetext(w,'preview')[-640:],flush=True)
 game(w)
 n.archive(w,w+'-cancel')
 assert result(w+'-cancel')==result('supplied')
 assert packstats(w+'-cancel')==packstats('supplied')
finally:n.step(w,'quit')
