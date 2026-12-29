from rangeplay import *
import sys
for test in sys.argv[2:]:
 w=sys.argv[1]+'-'+test
 src='../CombatRange20261216/marsh-out'
 start(w,src)
 def ready(s):
  print(w,brief(s),[line for line in s.splitlines() if line.startswith(('effects=','blocked=','visible-frog'))][:3],messages(s)[-6:],flush=True)
 try:
  s=shot(w,'sleepfixture '+test+';wait 0.32','start')
  ready(s)
  for j in range(5):
   if 'hp=0 ' in s or 'input=Normal' not in s:break
   cmd='tap D' if test=='frog' and j<2 else 'tap Period'
   s=shot(w,cmd+';wait 0.42','wait'+str(j))
   ready(s)
   if j==1 and s.startswith('input=Normal') and 'hp=0 ' not in s:n.archive(w,w+'-second')
   if test=='frog' and 'blocked=True' not in s:break
  if 'hp=0 ' not in s and s.startswith('input=Normal'):n.archive(w,w+'-last')
 finally:n.step(w,'quit')
