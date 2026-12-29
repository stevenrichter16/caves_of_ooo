from course import *
w='coarse-pack'
start(w,coarse)
try:
 pack(w);select(w,'coarse grit');choose(w,'scatter grit west')
 assert 'No slip risk' in show(w,'preview')
 n.step(w,'tap Enter;wait 0.36');log(w);game(w)
 n.archive(w,w+'-paid');assert facts(w+'-paid')==facts('coarse-ground-paid')
 rows=atwest(w,'west');assert 'grit (11 turns)' in show(w,'after')
finally:n.step(w,'quit')
