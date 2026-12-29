from encounter import *
merchant='../ShrineOffering20261215/reopen-after'
def shop(w,confirm=False):
 start(w,merchant)
 try:
  aim(w)
  shot(w,'tap W','on')
  shot(w,'tap W','behind')
  shot(w,'tap S;wait 0.13;tap D;wait 0.13;tap A;wait 0.13;tap D','beside')
  if not confirm:
   shot(w,'rep 9 W','far');stop(w);n.archive(w,w+'-cancel');assert proof(w+'-cancel')==proof(merchant)
  else:
   shot(w,'tap A;wait 0.14;tap W','aim')
   n.step(w,'tap Enter;wait 1.1')
   summarize(w,'after');shot(w,'','result')
   if state(w).startswith('input=Normal\n'):
    n.archive(w,w+'-paid');assert proof(w+'-paid')[1]==proof(merchant)[1]+10
 finally:n.step(w,'quit')
if __name__=='__main__':shop('shop')
