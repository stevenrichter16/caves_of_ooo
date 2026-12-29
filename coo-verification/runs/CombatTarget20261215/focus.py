from pair import *
def photo(w,tag):
 print(tag,state(w).splitlines()[:2],flush=True);n.step(w,'shot '+tag+';wait 0.48')
def run(w):
 start(w,src)
 try:
  print(state(w)[:2350],flush=True)
  n.step(w,'tap L;wait 0.25;tap S;wait 0.25');photo(w,'south')
  n.step(w,'tap D;wait 0.25');photo(w,'southeast')
  n.step(w,'tap Period;rep 6 W;wait 0.3');photo(w,'north')
  n.step(w,'tap Escape;wait 0.3;tap Return;wait 0.28');log(w);photo(w,'aim')
  if 'input=AwaitingDirection' in state(w):n.step(w,'tap Escape;wait 0.22');log(w)
  if state(w).startswith('input=Normal\n'):
   n.archive(w,w+'-exit');assert proof(w+'-exit')==proof(src)
 finally:n.step(w,'quit')
if __name__=='__main__':run('observe')
