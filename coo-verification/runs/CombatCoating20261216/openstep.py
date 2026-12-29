from proof import *
def seed(w,monster,kind=''):
 with session(w,'../CombatDouse20261216/learn-save') as j:
  a=obs(w,'watch;set-grip '+monster+' '+kind+';wait .19','setup')
  for i in range(1,7):
   if ' grip=/' not in line(w,'setup' if i==1 else 'wait'+str(i-1)):break
   a=obs(w,'tap Period;wait .38','wait'+str(i))
   if mode(a)!='Normal':return
  tag='wait'+str(i-1) if i>1 else 'setup'
  if ' grip=/' not in line(w,tag):commit(w,tag,a)
  log(w)
def play(w,src,kind):
 with session(w,src+'-save') as j:
  a=obs(w,'watch;wait .17','loaded')
  for x in kind.split('+')[:-1]:a=obs(w,'grip-variant '+x,'set-'+x)
  k=kind.split('+')[-1]
  cmd={'jet':'tap Digit4;wait .27;tap Numpad6','zap':'tap Digit5;wait .27;tap Numpad6','step':'tap Numpad1','wait':'tap Period','cancel':'tap Digit4;wait .28;tap Escape'}[k]
  a=obs(w,cmd+';wait .67','action')
  if mode(a)!='Normal':print('menu',n.snap(w,'block')[:15]);return
  tag='action'
  if k=='step' and ' grip=/' not in line(w,tag):
   tag='repeat';a=obs(w,'tap Numpad1;wait .29',tag)
  log(w);commit(w,tag,a)
def loadgame(w,src,key=''):
 with session(w,src+'-save') as j:
  z=confirm(w,src)
  if key:obs(w,'tap '+key+';wait .53','next');log(w)
def bank(w,kind):
 with session(w,'river-save') as j:
  z=obs(w,'watch;grip-variant '+kind+';wait .2','loaded')
  for i in range(1,6):
   tag='wait'+str(i)
   z=obs(w,'tap Period;wait .43',tag)
   if mode(z)!='Normal':return
   if 'drowning damage' in z or 'held under the water' in z:break
  log(w);commit(w,tag,z)
if __name__=='__main__':
 for spec in sys.argv[1:]:
  print('RUN',spec,flush=True);fn,*args=spec.split(':');globals()[fn](*args)
