from rangeplay import *
def branchintro(w,src,keys):
 start(w,src)
 try:
  pre=now(w,keys,'start')
  ready=now(w,'tap Digit4','line')
  assert 'input=AwaitingDirection' in ready
  back=now(w,'tap Escape','back')
  assert brief(back)==brief(pre)
  n.archive(w,w+'-ready')
 finally:n.step(w,'quit')
def clear(w,src,steps):
 start(w,src)
 try:
  for i,keys in enumerate(steps):
   pre=now(w,keys+';wait 0.32','pos'+str(i))
   if 'input=Normal' not in pre or 'hp=0' in pre:break
   ready=now(w,'tap Digit4','line'+str(i))
   if 'input=AwaitingDirection' not in ready:break
   n.step(w,'tap Escape;wait 0.22');n.archive(w,w+'-p'+str(i))
 finally:n.step(w,'quit')
