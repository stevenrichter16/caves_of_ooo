from rangeplay import *
def briefest(s):
 return [l for l in s.splitlines() if l.startswith(('zone=','effects=','blocked='))]
def snap(w,k,label):
 s=shot(w,k+';wait 0.36' if k else 'wait 0.22',label)
 print(w,label,briefest(s),messages(s)[-6:],flush=True)
 return s
for cond in ('cloud','once'):
 w='quiet-'+cond
 start(w,seed)
 try:
  init=snap(w,'sleepfixture '+cond,'start')
  first=snap(w,'tap Period','first');assert 'blocked=True' in first.splitlines()
  assert messages(first).count('You fall asleep.')==1
  assert 'You wake up.' not in messages(first)
  n.archive(w,w+'-mid')
 finally:n.step(w,'quit')
 a=w+'-cont';start(a,w+'-mid')
 try:
  same=snap(a,'','held');assert briefest(same)==briefest(first)
  for i in range(5):
   s=snap(a,'tap Period','wait'+str(i))
   if 'blocked=False' in s.splitlines():break
  if cond=='once':
   assert 'blocked=False' in s.splitlines() and messages(s).count('You wake up.')==1
   n.archive(a,w+'-end')
 finally:n.step(a,'quit')
 if cond=='once':
  z=w+'-awake';start(z,w+'-end')
  try:
   held=snap(z,'','held');assert briefest(s)==briefest(held)
  finally:n.step(z,'quit')
