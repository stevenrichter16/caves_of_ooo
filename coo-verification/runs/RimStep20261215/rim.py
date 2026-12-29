from basket import *
meadow='../EmptyCache20261215/meadow-walked'
cave='../CaveObstacle20261215/limestone-walk-beside'
def inspect(w,di,name):
 rows=n.cm(w,di,name+'-open');print(name,rows[:16],flush=True)
 n.pick(w,rows,'examine');snap(w,name);back(w)
def status(w):
 lines=state(w).splitlines();return next(s for s in lines if s.startswith("zone=")),[s[5:] for s in lines if s.startswith("log: ")]
def step(w,di):
 before=status(w)
 n.step(w,'tap '+di+';wait 0.24');after=status(w);print('step',di,before[0],after[0],after[1][-3:],flush=True);return before,after
def prior(w,src,di,travel):
 start(w,src)
 try:
  if travel:n.walk(w,src,50,16,w+'-beside')
  print('approach',status(w),flush=True);inspect(w,di,'stone')
  a,b=step(w,di);c,e=step(w,di)
  print('blocked unchanged?',a==b==e,flush=True);n.archive(w,w+'-before')
  step(w,'D' if travel else 'W')
 finally:n.step(w,'quit')
if __name__=='__main__':prior('grove',meadow,'W',True);prior('rock',cave,'A',False)
