from browse import *
w='prior-pickup-info';src='../AffordableTrade20261214/space-for-one-in-crate'
start(w,src)
try:
 d=approach(w,'18295');q=n.cm(w,d,'crate-menu')
 if not any(x.lower().startswith('open') for x in q):
  n.pick(w,q,'everything here');q=n.snap(w,'stacked');n.pick(w,q,'crate');q=n.snap(w,'crate')
 n.pick(w,q,'open');q=n.snap(w,'crate-pickup');print('LOOT',q,flush=True);capture(w,'weight-on-picker')
 n.step(w,'tap F1;wait .22');q=n.snap(w,'item-info');print('INFO',q,flush=True);capture(w,'weight-on-details')
 game(w);n.archive(w,'unchanged-crate-info')
finally:n.step(w,'quit')
