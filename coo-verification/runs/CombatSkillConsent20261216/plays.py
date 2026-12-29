from replay import *
import contextlib
field='../../checkpoints/FrostSpringTrap20261127/ArmedWater'
@contextlib.contextmanager
def session(w,src):
 start(w,src)
 try:yield
 finally:n.step(w,'quit')
def act(w,k,t,pic=True):
 n.step(w,k+';wait .35;rend-read'+(';scene '+t+';wait .22' if pic else ''))
 s=state(w);o=(r/w/'rend.txt').read_text().splitlines()[-1]
 (r/w/(t+'.txt')).write_text(s);(r/w/(t+'.obs')).write_text(o+'\n')
 print(t,s.splitlines()[0][:38],o[:169],[l[5:99] for l in s.splitlines() if l.startswith('log:')][-2:],flush=True)
 return s,o
def run(w,mode,src=None):
 with session(w,src or field):
  if src:
   s,o=act(w,'watch','loaded');n.archive(w,w+'-saved')
   return
  act(w,'watch;rend-setup '+mode,'ready',False)
  act(w,'tap Digit3','aim')
  if mode=='cancel':
   act(w,'tap Escape','cancel');return
  s,o=act(w,('tap Numpad4' if mode=='empty' else 'tap Numpad8'),'cast')
  if mode=='veto' and not w.startswith('before'):
   act(w,'allow-buff;tap Digit3;wait .33;tap Numpad8','retry')
   return
  if w.startswith('before') or mode in ('missing','empty','veto'):return
  if s.startswith('input=Normal'):
   n.archive(w,w+'-saved')
   act(w,'tap L;wait .24;tap Numpad8','look')
   act(w,'tap Escape;wait .25;tap Digit3','again',False)
if __name__=='__main__':run(*sys.argv[1:])
