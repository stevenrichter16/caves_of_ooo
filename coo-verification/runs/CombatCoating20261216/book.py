from chase import *
import packbed as bag
from nextcare import base
w=sys.argv[1]
with session(w,base) as j:
 print(place(state(w)),packline(state(w)),flush=True)
 bag.pack(w);print(bag.inventory_rows(w),flush=True);bag.select(w,'watering grimoire')
 print(bag.itemopts(w),flush=True);bag.choose(w,'read')
 s=act(w,'tap Enter;wait .6','read',True)
 print(mode(s),place(s),brief(s)[-3:], n.snap(w,'response')[:20],flush=True)
 if len(sys.argv)>2:
  s=act(w,sys.argv[2]+';wait .52','result',True)
  print(mode(s),place(s),brief(s)[-3:],n.snap(w,'out')[:15],flush=True)
 bag.game(w)
 print(place(state(w)),packline(state(w)),[l for l in state(w).splitlines() if l.startswith('UI Gameplay')][:1],flush=True)
 n.archive(w,w+'-save')
