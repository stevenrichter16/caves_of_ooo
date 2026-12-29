import sys
args=list(sys.argv)
from checkwick import *
seed='supply-wick-start'
def trial(w,term,stop=False):
 start(w,seed)
 try:
  orig=saved(seed);o=opts(w,'before');n.pick(w,o,'ignite')
  rows=n.snap(w,'all');row(w,rows,term,'source');game(w);assert now(w,'cancel')==orig
  rows=opts(w,'again');n.pick(w,rows,'ignite');options=n.snap(w,'choice');n.pick(w,options,term);watch(w)
  print('LIGHTLOG',[l for l in state(w).splitlines() if l.startswith('log:')][-3:],flush=True)
  lit=now(w,'lit');lines=opts(w,'lit');n.pick(w,lines,'extinguish');watch(w)
  print('OUTLOG',[l for l in state(w).splitlines() if l.startswith('log:')][-3:],flush=True)
  out=now(w,'out')
  lines=opts(w,'out');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':trial(args[1],args[2])
