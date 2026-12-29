from lightcheck import *
w='grasp'
start(w,'room-taken')
try:
 facts('room-taken');pack(w);select(w,'torch');choose(w,'equip (auto)');n.step(w,'tap Enter;wait 0.38');watch(w);n.step(w,'tap Enter;wait 0.45');watch(w)
 game(w);save(w,'held');n.step(w,'tap Period;wait 0.34');save(w,'wait');pack(w);select(w,'torch');print(itemopts(w));choose(w,'examine');n.step(w,'tap Enter;wait 0.3');show(w,'held')
finally:n.step(w,'quit')
