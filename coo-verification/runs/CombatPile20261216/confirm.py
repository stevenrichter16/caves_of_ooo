from rangeplay import *
import sys
def read(s):
 return [line for line in s.splitlines() if line.startswith(('zone=','effects=','blocked=','visible-frog'))]
def see(w,cmd,label):
 s=shot(w,cmd+';wait 0.36' if cmd else 'wait 0.14',label)
 print(w,label,' '.join(read(s)),messages(s)[-5:],flush=True)
 return s
def trial(w,typ,src):
 start(w,src)
 try:
  base=see(w,'sleepfixture '+typ if typ!='wait' else '','start')
  if typ=='frog':
   see(w,'tap L;wait 0.22;tap D','look')
   game(w)
  s=see(w,'tap D' if typ=='frog' else 'tap Period','first')
  if s.startswith('input=Normal') and 'hp=0 ' not in s:
   n.archive(w,w+'-mid')
  else:return
 finally:n.step(w,'quit')
 a=w+'-cont';start(a,w+'-mid')
 try:
  same=see(a,'','held')
  assert read(s)==read(same),(read(s),read(same))
  if typ=='frog':return
  for j in range(4 if typ=='once' else 1):
   s=see(a,'tap Period','next'+str(j))
   if 'hp=0 ' in s or 'input=Normal' not in s:return
   if 'blocked=False' in s.splitlines():break
  n.archive(a,w+'-end')
 finally:n.step(a,'quit')
 if typ=='once':
  q=w+'-awake';start(q,w+'-end')
  try:
   same=see(q,'','held')
   assert read(s)==read(same)
  finally:n.step(q,'quit')
for role in sys.argv[2:]:
 src='../CombatRange20261216/marsh-out'
 if role in ('acid','wait'):src='../CombatRetreat20261216/dew1-end'
 trial(sys.argv[1]+'-'+role,'once' if role=='acid' else role,src)
