from follow import *
from browse import inventory_rows
def tend(w):
 start(w,'new-press-paid')
 try:
  n.step(w,'tap S;wait 0.31')
  pack(w)
  print(inventory_rows(w))
  select(w,'torch');actions=itemopts(w);print('torch1',actions)
  if not any('extinguish' in t for t in actions):
   n.step(w,'tap Escape;wait 0.2;tap Down;tap Enter;wait 0.18');print('other',itemopts(w))
  if any('extinguish' in t for t in itemopts(w)):
   choose(w,'extinguish');n.step(w,'tap Enter;wait 0.31');watch(w)
  else:return
  game(w);n.archive(w,w+'-dark')
  lights(w+'-dark');pack(w);select(w,'lamp oil');print('ready',itemopts(w));choose(w,'refill');capture(w,'refill')
  n.step(w,'tap Enter;wait 0.36');watch(w);game(w);n.archive(w,w+'-used')
  after=bench(w+'-used');t=lights(w+'-used')
  n.step(w,'tap F2;wait 0.26');print('fuel log',capturetext(w,'fuel')[-536:])
  assert not any(v[1]=='LampOil'for v in after[1]) and all(x[0]==50 for x in t.values())
 finally:n.step(w,'quit')
 start(w+'-later',w+'-used')
 try:
  n.archive(w+'-later',w+'-kept');assert bench(w+'-kept')==after and lights(w+'-kept')==t;print('OK fuel kept')
 finally:n.step(w+'-later','quit')
if __name__=='__main__':tend(sys.argv[1])
