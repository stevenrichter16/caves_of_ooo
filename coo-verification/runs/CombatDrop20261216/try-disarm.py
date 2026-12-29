from proof import *
def play(w,k):
 with session(w,'study-save'):
  a=obs(w,'second-item;wait .3' if k=='both' else 'wait .16','start')
  x=obs(w,'tap Digit7;wait .2','target')
  assert mode(x)=='AwaitingDirection'
  z=obs(w,'tap '+('Escape' if k=='cancel' else 'Numpad6')+';wait .46','result')
  assert mode(z)=='Normal'
  log(w)
  if k=='cancel':
   assert line(w,'start')==line(w,'result') and snapshots(a)==snapshots(z)
   return
  assert 'ground=5071/Dagger' in line(w,'result'),line(w,'result')
  commit(w,'result',z)
  t=obs(w,'tap Period;wait .47','later')
  log(w)
def show(w,src):
 with session(w,src+'-save'):
  z=confirm(w,src)
  a=obs(w,'tap C;wait .22;tap Numpad6;wait .36','inspect')
  capture(w,'choices')
  print((r/w/'choices.labels.txt').read_text()[-410:],flush=True)
if __name__=='__main__':
 if sys.argv[2]=='see':show(sys.argv[1],sys.argv[3])
 else:play(sys.argv[1],sys.argv[2])
