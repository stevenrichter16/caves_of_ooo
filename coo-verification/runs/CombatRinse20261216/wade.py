from replay import *
from contextlib import contextmanager
@contextmanager
def session(w,src):
 start(w,src)
 try: yield
 finally: n.step(w,'quit')
def act(w,keys,t,pic=True):
 n.step(w,keys+';wait .36;read-order'+(';scene '+t+';wait .23' if pic else ''))
 s=state(w);o=(r/w/'order.txt').read_text().splitlines()[-1]
 (r/w/(t+'.txt')).write_text(s);(r/w/(t+'.obs')).write_text(o+'\n')
 print(t,o[:130],[x[5:108] for x in s.splitlines() if x.startswith('log:')][-3:],flush=True)
 return o
def play(w,mode,src=None):
 with session(w,src or '../PeatWater20261215/reedbank-drank'):
  if src:
   o=act(w,'watch','continued')
   saved=(r/src.replace('-save','')/'outcome.obs').read_text().strip()
   assert saved==o,(saved,o)
   act(w,'tap Period','later')
   n.archive(w,w+'-resaved');return
  setup={'glow':';swap-pool bog-mire lantern-beetle-ichor','dark':';swap-pool lantern-beetle-ichor water','resin':';swap-pool bog-mire felling-counter-resin'}.get(mode,'')
  a=act(w,'watch'+setup+';tap Numpad7;wait .35;tap Period','before',False)
  if mode in ('short','tie'):act(w,'coating-volume '+('38' if mode=='short' else '37'),'thick',False)
  key='Numpad3' if mode=='bank' else 'Numpad2'
  b=act(w,'tap '+key,'outcome')
  n.archive(w,w+'-save')
if __name__=='__main__':play(*sys.argv[1:])
