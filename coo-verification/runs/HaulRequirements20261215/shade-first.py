from walkforage import *
w='shelter-first'
source='../WorkshopShift20261213/earned-frontier-worksite'
start(w,source)
try:
 watch(w);print('started',state(w)[:205],flush=True)
 n.step(w,'tap I;wait 0.3');print(next(s for s in state(w).splitlines() if s.startswith('slots:')),flush=True);game(w)
 for command in ['tap Numpad9;rep 4 D','rep 5 D','rep 4 Numpad3','rep 3 Numpad3']:
  n.step(w,command+';wait 0.4');watch(w);print(state(w)[:155],flush=True)
  if 'input=Normal' not in state(w) or 'hp=0 ' in state(w):break
 if 'at=61,22 ' in state(w):
  n.step(w,'tap Period;wait 0.35');watch(w);n.archive(w,'wall-edge')
  for d,t in [('W','bedroll'),('Numpad9','inside'),('Period','ground')]:
   rows=look(w,d,t);print(t,rows[:18],flush=True)
   if 'examine' in ' '.join(rows).lower():
    n.pick(w,rows,'examine');print(t,capturetext(w,t+'-read')[:575],flush=True)
   game(w)
finally:n.step(w,'quit')
