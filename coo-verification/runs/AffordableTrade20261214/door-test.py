from store import *
w='doorway';start(w,'partial-paid')
def select_door(w,code):
 d=approach(w,code);m=n.cm(w,d,'tile-'+code)
 if 'close door' not in m and 'open door' not in m:
  n.pick(w,m,'everything here');m=n.snap(w,'occupants-'+code)
  n.pick(w,m,'door');m=n.snap(w,'door-'+code)
 return m
try:
 for door in ['52859','52861']:
  m=select_door(w,door);print(door,m,flush=True)
  action=next(v for v in m if v in ['close door','open door'])
  initial=state(w).splitlines()[1];n.pick(w,m,action);s=state(w);print('before',initial,'after',s.splitlines()[1],[l for l in s.splitlines() if 'door' in l.lower()][-6:],flush=True)
  game(w)
 n.archive(w,'after-doors')
finally:n.step(w,'quit')
