from browse import *
w='prior-sole';start(w,'../PickupWeight20261201/exact-fit-continued')
try:
 n.step(w,'tap W;wait .2');assert 'at=64,7' in state(w)
 pack(w);select(w,'dried meat');n.cmd(r/'play.py','pick',w,'Drop');n.step(w,'tap A;wait .1;tap Enter;wait .2');game(w);n.archive(w,'whole-fits')
 n.step(w,'tap S;wait .22;tap G;wait .2');q=n.snap(w,'clay');n.pick(w,q,'fire clay');game(w)
 n.step(w,'tap W;wait .20');assert 'at=64,7' in state(w)
 n.archive(w,'single-stack');a=read(r/'single-stack');print([i for i in entities(a,None) if i[1] == (64,7)],flush=True)
finally:n.step(w,'quit')
