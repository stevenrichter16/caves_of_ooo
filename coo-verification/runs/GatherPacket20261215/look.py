from camp import *
def compare(w,move):
 start(w,bank)
 try:
  if move:n.step(w,move+';wait 0.4')
  pack(w);select(w,'settling tray');print(w,itemopts(w),flush=True)
  if any("make camp" in s for s in itemopts(w)):
   choose(w,"make camp");print(capturetext(w,'kit')[-415:],flush=True)
   n.step(w,"tap Enter;wait 0.3");game(w);log(w);n.archive(w,w+'-out');items(w+'-out')
 finally:n.step(w,'quit')
if __name__=='__main__':
 compare('startbank','');compare('northbank','tap W');compare('awaybank','rep 4 S')
