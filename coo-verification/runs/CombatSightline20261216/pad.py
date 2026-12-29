from outcomes import *
def pad(w):
 start(w,src)
 try:
  aim(w)
  shot(w,'pad DpadDown;wait 0.17;pad DpadRight','direct')
  shot(w,'pad North','tile')
  n.step(w,'pad East;wait 0.24')
  summarize(w,'cancel')
  if 'input=InventoryOpen' not in state(w):return
  game(w);n.archive(w,w+'-cancel');assert proof(w+'-cancel')==proof(src)
 finally:n.step(w,'quit')
if __name__=='__main__':pad('pad')
