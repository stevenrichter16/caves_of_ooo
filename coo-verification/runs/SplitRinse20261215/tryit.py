from plants import *
edge='../NaturalIceApproach20261201/at-ice-edge'
def inspect(w,src,item='silver sand',where='A',direction='west'):
 start(w,src)
 try:
  log(w)
  rows=n.cm(w,where,'ground');print('ground',rows,flush=True);game(w)
  pack(w);print('held',inventory_rows(w),flush=True);select(w,item)
  print('menu',itemopts(w),flush=True)
  choose(w,'scatter grit '+direction);capture(w,'highlight');print('preview',(r/w/'highlight.labels.txt').read_text()[-820:],flush=True)
  game(w);pack(w);select(w,item);choose(w,'Examine');n.step(w,'tap Enter;wait 0.25');capture(w,'reader');print('reader',(r/w/'reader.labels.txt').read_text()[:680],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':inspect('dry-sheet',edge)
wet='../NaturalIceApproach20261201/candidate-water-ice-alive'
coarse='../CinderholdScreenedStock20261201/screened'
