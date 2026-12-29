from devices import *
w='west'
start(w,outside)
try:
 source=goods(outside);rows=look(w,'A','west');n.pick(w,rows,'lay a device here');options=n.snap(w,'choices');print('CHOICES',options,flush=True);capture(w,'west-choices')
 n.pick(w,options,'hush strip');watch(w);game(w);n.archive(w,w+'-laid')
 assert goods(w+'-laid')==goods('felt-laid');assert result(w+'-laid')[0]==4290
 rows=look(w,'A','laid');assert 'build unlit campfire' not in rows
 n.pick(w,rows,'take up the hush');watch(w);game(w);n.archive(w,w+'-clear')
 assert goods(w+'-clear')==source and result(w+'-clear')[0]==4300
finally:n.step(w,'quit')
