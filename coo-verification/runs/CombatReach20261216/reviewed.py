from pad import *
def detailed(run):
 final(run)
 pad(run+'pad')
 w=run+'clear'
 check(w,[('rep 2 W','unoccupied')])
 stock(src,w+'-paid',1)
 w=run+'beside'
 start(w,merchant)
 try:
  aim(w)
  shot(w,'tap Numpad9','shrine')
  n.step(w,'tap Enter;wait 1.1')
  shot(w,'','result');summarize(w,'after')
  if state(w).startswith('input=Normal\n'):
   n.archive(w,w+'-paid');stock(merchant,w+'-paid',1)
 finally:n.step(w,'quit')
if __name__=='__main__':detailed('fit-')
