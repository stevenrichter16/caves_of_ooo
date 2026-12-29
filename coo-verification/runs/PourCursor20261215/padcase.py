from verify import *
def controller(w):
 start(w,src)
 try:
  aim(w)
  shot(w,'pad DpadUp;wait 0.2;pad North','pad-all')
  shot(w,'pad East','pad-cancel')
  print('pad after',state(w)[:119],flush=True)
  game(w)
  rows=n.cm(w,'D','east-C');print('C actions',rows[:18],flush=True);game(w)
  n.archive(w,w+'-saved');assert stats(w+'-saved')==base
 finally:n.step(w,'quit')
if __name__=='__main__':controller('controls')
