from restplay import *
fire=['rest (about 1 hour)','rest until Dusk (about 4 hours)']
visit('brief',sumphold,'Numpad9','rest (',8820,60,fire)
visit('dusk',sumphold,'Numpad9','rest until',8820,180,fire)
recheck('later','dusk-woke','Numpad9')
w='just-before'
start(w,'sleep-woke')
try:
 for index in [1,2]:
  rows=look(w,'Period','short'+str(index));n.pick(w,rows,'sleep (');watch(w);game(w)
 n.archive(w,'last-ten');assert checkpoint('last-ten')[0]==3890
finally:n.step(w,'quit')
bed=['sleep (about 1 hour)','sleep until Height (less than an hour)']
visit('ten','last-ten','Period','sleep until',3890,10,bed)
visit('sixty','last-ten','Period','sleep (',3890,60,bed)
