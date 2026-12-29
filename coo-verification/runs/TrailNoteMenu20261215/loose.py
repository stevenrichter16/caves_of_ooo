from seedbaseline import *
w='loose'
start(w,'overfire-spot')
try:
 pack(w);select(w,'watering grimoire');print('opts',itemopts(w));choose(w,'drop');n.step(w,'tap Enter;wait 0.40');watch(w);game(w);n.archive(w,'loose-at-fire');inspect('loose-at-fire')
 rows=look(w,'Period','top');capture(w,'first')
 if '<< everything here' in rows:
  n.pick(w,rows,'everything here');opts=n.snap(w,'choice');print('choices',opts)
  if 'campfire' in opts:
   n.pick(w,opts,'campfire');print('reachable',capturetext(w,'found')[:448])
 game(w);n.archive(w,'loose-still');inspect('loose-still')
finally:n.step(w,'quit')
