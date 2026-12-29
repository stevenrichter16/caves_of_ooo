from course import *
import traceback
for attempt in range(2):
 try:
  resume('walk-treated-'+str(attempt),'sand-ground-paid')
  break
 except Exception:traceback.print_exc()
for attempt in range(3):
 w='from-pack-'+str(attempt)
 start(w,wet)
 try:
  pack(w);select(w,'silver sand');choose(w,'scatter grit west')
  assert 'Slippery ice (3 turns)' in show(w,'chosen')
  n.step(w,'tap Enter;wait 0.38');log(w)
  if ' hp=0 ' in state(w):continue
  game(w);n.archive(w,w+'-paid')
  assert facts(w+'-paid')==facts('sand-ground-paid')
  rows=atwest(w,'ground')
  assert 'grit (11 turns)' in show(w,'after')
  print('matched',w);break
 finally:n.step(w,'quit')
