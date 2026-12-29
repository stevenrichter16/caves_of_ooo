from devices import *
src='../PackCoals20261215/felt-laid'
w='old-west'
start(w,src)
try:
 goods(src);rows=look(w,'A','before');assert 'build unlit campfire' in rows
 n.pick(w,rows,'build unlit campfire');watch(w);game(w);n.archive(w,w+'-after');goods(w+'-after')
 a=read(r/(w+'-after')); print('overlap',[(i,bp) for k,(i,bp,b)in a['entries'].items() if a['cells'].get(k)==(14,15)])
 rows=look(w,'A','now');game(w)
finally:n.step(w,'quit')
