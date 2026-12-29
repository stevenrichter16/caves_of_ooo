from treecompare import *
def close(w,src):
 start(w,src)
 try:
  status(src)
  for i in range(32):
   rows=n.cm(w,'D','east'+str(i))
   if 'break' not in rows:
    print('END',i,rows[:15],flush=True);game(w);break
   if i==0 or i%5==0:print('STEP',i,rows[0],flush=True)
   n.pick(w,rows,'break');game(w)
  watch(w);n.archive(w,w+'-finish');status(w+'-finish')
 finally:n.step(w,'quit')
def reopen(w,src):
 start(w,src)
 try:
  rows=look(w,'D','return');game(w);n.archive(w,w+'-return');status(w+'-return')
 finally:n.step(w,'quit')
if __name__=='__main__':
 close('tree-end','tree-break-after')
 reopen('stump','tree-end-finish')
 reopen('cut-back','tree-cut-after')
