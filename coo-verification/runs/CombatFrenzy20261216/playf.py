from replay import *
import contextlib
town='../CombatOrders20261216/stay-save'
field='../../checkpoints/FrostSpringTrap20261127/ArmedWater'
@contextlib.contextmanager
def session(w,src):
 start(w,src)
 try: yield
 finally:n.step(w,'quit')
def act(w,k,t,pic=False):
 n.step(w,k+';wait .32;frenzy-read'+(';scene '+t+';wait .20' if pic else ''))
 s=state(w);o=(r/w/'frenzy.txt').read_text().splitlines()[-1]
 (r/w/(t+'.txt')).write_text(s);(r/w/(t+'.obs')).write_text(o+'\n')
 print(t,s.splitlines()[0][:47],o[:182],[l[5:95] for l in s.splitlines() if l.startswith('log:')][-2:],flush=True)
 return s,o
def trial(w,mode,src=None):
 npc=mode.startswith('npc')
 with session(w,src or (field if npc or mode=='field' else town)):
  if src:
   s,o=act(w,'watch','resume',True)
   if w.endswith('check'):n.archive(w,w+'-saved');return
  else:
   s,o=act(w,'watch;frenzy-setup '+mode,'ready')
   if npc:
    if mode!='npc-close':act(w,'frenzy-npc','applied',True)
    for i in range(1,4):s,o=act(w,'tap Period','npc'+str(i),i==2)
    n.archive(w,w+'-saved');return
   k='tap Period' if mode=='wait' else 'tap Digit3'
   s,o=act(w,k,'commit',True)
   if mode in ('missing','veto'):return
   assert s.startswith('input=Normal'),s[:250]
   if mode!='wait':
    act(w,'tap L','look',True)
    act(w,'tap Escape','close')
    act(w,'tap Digit3','retry')
   s,o=act(w,'tap Period','wait',True)
   n.archive(w,w+'-saved')
   if w.startswith('before') or mode=='field':return
  for i,k in enumerate(['tap Numpad3','tap Period','tap Period','tap Period','tap Period']):
   s,o=act(w,k,'turn'+str(i+1),i in (0,2,3))
   if not s.startswith('input=Normal'):break
  if s.startswith('input=Normal'):n.archive(w,w+'-end')
if __name__=='__main__':
 trial(*sys.argv[1:])
