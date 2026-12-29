from devices import *
src='../PackCoals20261215/felt-laid'
w='reverse'
start(w,src)
try:
 goods(src);rows=look(w,'A','before');assert 'build unlit campfire' not in rows
 n.pick(w,rows,'take up the hush');watch(w);game(w);n.archive(w,w+'-clear');assert goods(w+'-clear')==goods(outside)
 rows=look(w,'A','clear');assert 'build unlit campfire' in rows and any('lay a device here' in e.lower() for e in rows)
 capture(w,'clear-menu');n.pick(w,rows,'build unlit campfire');watch(w);game(w);n.archive(w,w+'-after')
 assert goods(w+'-after')==goods(outside);a=read(r/(w+'-after'));print('NOW',at(a,'FieldCampfire',(14,15)),flush=True)
 rows=look(w,'A','camp');assert not any('lay a device here' in e.lower() for e in rows);capture(w,'built');game(w)
finally:n.step(w,'quit')
