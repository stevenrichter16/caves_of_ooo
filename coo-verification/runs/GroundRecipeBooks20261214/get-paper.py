from browse import *
w='prior-get-paper';start(w,'../AffordableTrade20261214/paid-for-seeds')
try:
 d=approach(w,'10009');q=n.chat(w,d,'met-elder');print('elder',q[-35:],flush=True)
 q=n.choose(w,q,'watch lantern','lantern');q=n.choose(w,q,'take the recipe','paper-given')
 game(w);n.archive(w,'paper-given');pack(w);print(inventory_rows(w),flush=True);select(w,'lantern oil recipe')
 print(n.snap(w,'paper-read-in-pack')[-12:],flush=True);n.cmd(r/'play.py','pick',w,'Drop');game(w);n.archive(w,'sill-paper-ground')
 print(state(w).splitlines()[:7],flush=True)
finally:n.step(w,'quit')
