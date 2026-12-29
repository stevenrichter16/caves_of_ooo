from checkaim import *
def check():
 w='unseen-edge'
 start(w,src)
 try:
  aim(w)
  for move in ['rep 9 W','rep 7 A','rep 8 A','rep 8 S','rep 9 S','rep 15 D;rep 6 S','rep 15 D','rep 12 W','rep 12 W']:
   n.step(w,move+';wait 0.28')
   o=state(w)
   a=next(l for l in o.splitlines() if l.startswith('focus='))
   print(o.splitlines()[1],a[:143],flush=True)
   assert 'tick=3610 ' in o
   if 'visible=False' in o and 'uncertain' in a:
    shot(w,'','unknown');assert all(v not in a for v in ('Soaked','HP ','sari-snake'));break
  stop(w);n.archive(w,w+'-saved');assert proof(src)==proof(w+'-saved')
 finally:n.step(w,'quit')
check()
