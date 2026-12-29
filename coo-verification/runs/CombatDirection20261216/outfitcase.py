from importlib import import_module
m=import_module('try-outfit')
from rangeplay import *
tab=m.tab
def rec(w,cmd,name,pic=False):
 st=m.see(w,cmd,name)
 if pic:
  capture(w,name)
 words=(r/w/(name+'.labels.txt'))
 if words.exists():print('LABELS',name,' | '.join(words.read_text().splitlines()[-16:]),flush=True)
 return st
def trial(w,after=False):
 start(w,'../CombatRange20261216/marsh-out')
 try:
  st=rec(w,'tap I;wait 0.25;'+tab+';wait 0.25;tap Enter;wait 0.3;tap Down','empty')
  assert 'inventory pane=5' in st
  rec(w,'tap Escape;wait 0.27;tap S;wait 0.32;tap Enter','first')
  rec(w,'tap Escape;wait 0.24;tap I;wait 0.25;tap E;wait 0.23;'+tab+';wait 0.30;tap S;wait 0.25;tap Enter','second')
  s=rec(w,'tap Enter;wait 0.22;tap Down','switch',True)
  assert 'slots: Body (empty)' in s
  rec(w,'tap Escape','canceled')
  s=rec(w,'tap Enter;wait 0.24;rep 2 Down;wait 0.25;tap Enter','same')
  assert 'inventory pane=5' in s
  s=rec(w,'tap Enter;wait 0.23;tap Down;wait 0.21;tap Enter;wait 0.55','paid')
  if s.startswith('input=Normal'):n.archive(w,w+'-archived')
 finally:n.step(w,'quit')
if __name__=='__main__':trial('choice-command')
