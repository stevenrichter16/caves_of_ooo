from dew import *
def gather(w,src,sequence):
 start(w,src)
 try:
  n.step(w,sequence+';wait 0.31;shot world;wait 0.26');watch(w)
 finally:n.step(w,'quit')
gather('held-view','caught-waited3','tap D;wait 0.22;tap D')
gather('free-view','caught-tonic','tap D')
