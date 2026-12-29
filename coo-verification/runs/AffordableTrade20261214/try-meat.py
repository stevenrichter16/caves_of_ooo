from store import *
w='partial-meat';start(w,'meals-on-ground')
try:
 n.step(w,'tap G;wait .15');q=n.snap(w,'pile');n.pick(w,q,'fire clay');game(w);n.archive(w,'space-for-one')
 n.step(w,'tap G;wait .18');q=n.snap(w,'which');print(q,flush=True);n.step(w,'tap Down;wait .1');q=n.snap(w,'selected');print(q,flush=True)
 n.step(w,'tap Enter;wait .2');q=n.snap(w,'attempted');print('attempt',q,flush=True)
 capture(w,'no-count');game(w);n.archive(w,'after-whole-refusal')
 q=n.cm(w,'Numpad5','self');print('C',q,flush=True)
 if any('everything here' in t for t in q):
  n.pick(w,q,'everything here');q=n.snap(w,'objects');print('objects',q,flush=True);n.pick(w,q,'dried meat');q=n.snap(w,'ground-meat');print('food',q,flush=True)
finally:n.step(w,'quit')
