from lightcheck import *
w='room'
start(w,src)
try:
 facts(src);n.step(w,'tap A;wait 0.34');watch(w)
 pack(w);select(w,'peat-packing');print(itemopts(w));choose(w,'drop');n.step(w,'tap Enter;wait 0.35');game(w);watch(w);n.step(w,'tap D;wait 0.36')
 after=save(w,'base');assert after[4]==after[5]==(34,12)
 get(w);assert save(w,'taken')[2]
 pack(w);select(w,'torch');print(itemopts(w));choose(w,'examine');n.step(w,'tap Enter;wait 0.3');show(w,'packed');game(w)
 n.step(w,'tap Period;wait 0.32');save(w,'stowed')
 pack(w);select(w,'torch');choose(w,'equip');n.step(w,'tap Enter;wait 0.35');show(w,'hold');watch(w)
finally:n.step(w,'quit')
