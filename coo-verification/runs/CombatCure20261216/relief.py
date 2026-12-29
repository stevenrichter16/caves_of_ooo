from fog import *
import time
def stats(s):
 return [x[5:] for x in s.splitlines() if x.startswith("log: ") and ('confused' in x or 'absentmint' in x)]
def take(w,which='step',src='../CombatConfusion20261216/new-leaf-save'):
 with session(w,src):
  s,o=step(w,'wait .15','begin',True)
  assert 'agi20:dv8:raw-2:cf4' in o and o.startswith("3830 "),o
  if which in ('step','wait','back'):
   s,o=step(w,'tap Numpad4','west')
  if which=='wait':
   s,o=step(w,'rep 4 Numpad4','clear',True)
  else:
   if which=='back':
    p.pack(w);p.select(w,'absentmint');p.choose(w,'apply')
    step(w,'tap Escape;wait .3;tap Escape','canceled',True)
    assert state(w).startswith('input=Normal')
   s,o=use(w,'absentmint','apply');assert s.startswith('input=InventoryOpen'),s[:120]
   s,o=step(w,'tap Escape','report',True)
  print('AFTER',w,stats(s),o[:99],flush=True)
  assert s.startswith('input=Normal')
  n.archive(w,w+'-saved')
def reopen(w):
 with session(w+'-check',w+'-saved'):
  s,o=step(w+'-check','wait .15','resume',True)
  print('RELOADED',w,stats(s),o[:124],flush=True)
  n.archive(w+'-check',w+'-resaved')
if __name__=='__main__':
 for t in sys.argv[1:]:
  if t.startswith('check-'):reopen(t[6:])
  else:take(t,t.split('-')[-1])
