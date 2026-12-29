from replay import *
import contextlib,re
seed='../../checkpoints/FrostSpringTrap20261127/ArmedWater'
@contextlib.contextmanager
def session(w,source=seed):
 start(w,source)
 try:yield
 finally:n.step(w,'quit')
def step(w,k,tag,pic=False):
 n.step(w,k+';wait .41;read-wall'+(';scene '+tag+';wait .2' if pic else ''))
 s=state(w);o=(r/w/'wall.txt').read_text().splitlines()[-1]
 (r/w/(tag+'.txt')).write_text(s);(r/w/(tag+'.obs')).write_text(o+'\n')
 print(tag,s.splitlines()[0],o,[x[:96] for x in s.splitlines() if x.startswith('log:')][-2:],flush=True)
 return s,o
def go(w,role):
 with session(w):
  mode='clear' if role in ('walk','hold') else role
  direction='Numpad3' if role in ('diag','corner','next') else 'Numpad6'
  s,o=step(w,'wall-case '+mode,'base')
  if role=='next':
   a,b=step(w,'arc-click','click',True)
   if 'input=AwaitingDirection' in a:step(w,'tap Escape','cancel-mouse')
  a,b=step(w,'tap Digit3','aim',True)
  assert o==b and 'input=AwaitingDirection' in a
  if role in ('field','walk','hold'):
   a,b=step(w,'tap Escape','back')
   assert b==o
   if role!='field':
    step(w,'tap '+('Numpad4' if role=='walk' else 'Period'),'retreat',True)
    step(w,'tap Numpad4','further',True)
    return
   step(w,'tap Digit3;wait .2;padpoint 1 0','point',True)
   a,b=step(w,'padstep 1 0;wait .28','cast',True)
  else:a,b=step(w,'tap '+direction+';wait .42','cast',True)
  if 'input=Normal' not in a:return
  n.archive(w,w+'-save')
  if ' ice=' in b:
   step(w,'tap Numpad4;wait .3','retreat',True)
   if role=='thaw':step(w,'rep 6 Period','end',True)
if __name__=='__main__':go(*sys.argv[1:])
