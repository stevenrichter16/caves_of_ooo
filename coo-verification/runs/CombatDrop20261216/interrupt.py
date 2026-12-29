from proof import *
def run(w,kind):
 with session(w,'study-save'):
  a=obs(w,'drop-probe '+kind+';wait .1','start')
  x=obs(w,'tap Digit7;wait .23','target')
  assert mode(x)=='AwaitingDirection'
  z=obs(w,'tap '+('Escape' if kind=='cancel' else 'Numpad6')+';wait .46;drop-stop;wait .2','result')
  assert mode(z)=='Normal',mode(z)
  log(w)
  if kind=='cancel':
   assert line(w,'start')==line(w,'result') and snapshots(a)==snapshots(z)
   return
  commit(w,'result',z)
def inspect(w,base,kind):
 with session(w,base+'-save'):
  z=confirm(w,base)
  if kind=='pickup':
   a=obs(w,'tap C;wait .22;tap Numpad5;wait .4','inspect')
   capture(w,'choices')
  if kind=='retry':
   x=obs(w,'tap Digit7;wait .24','target',True)
   assert mode(x)=='AwaitingDirection'
   obs(w,'tap Escape;wait .2','cancel')
   assert line(w,'cancel')==line(w,'continued')
if __name__=='__main__':
 for spec in sys.argv[1:]:
  args=spec.split(':')
  if len(args)==2:run(*args)
  else:inspect(*args)
