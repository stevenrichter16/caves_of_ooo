from fieldhaul import *
trail='../WorkshopShift20261213/earned-working-box'
w='brush-edge'
start(w,trail)
try:
 details(trail)
 rows=look(w,'Numpad9','brush');capture(w,'boughs')
 if 'examine' in rows:
  n.pick(w,rows,'examine');print('brush text',capturetext(w,'read')[:525])
 game(w);rows=look(w,'D','near');game(w)
 if any('build unlit campfire' in t.lower() for t in rows):
  rows=look(w,'D','start');n.pick(w,rows,'build unlit campfire');watch(w);game(w)
  n.archive(w,w+'-camp');details(w+'-camp')
  rows=look(w,'D','campfire');capture(w,'at-fire');game(w)
  rows=look(w,'Numpad9','beside');capture(w,'near-fire');game(w)
finally:n.step(w,'quit')
