from proof import *
w=sys.argv[1]
with session(w,'../CombatGear20261216/proof-pack-save'):
 z=obs(w,'supply-hand Cudgel 0;wait .15','before')
 assert 'left hand:cudgel/True' in line(w,'before')
 s=act(w,'tap X;wait .33;rep 5 E;wait .39','shop')
 capture(w,'book')
 print((r/w/'book.labels.txt').read_text()[:780],flush=True)
