from clay import *
def reach(w,src):
 start(w,src)
 try:
  n.step(w,'tap A;tap Numpad1;wait 0.35');watch(w);v=arch(w,'start')
  for key in ['A','W','Numpad1','Numpad7']:
   rows=n.cm(w,key,'c-'+key);print('C',key,rows[:22],flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':reach('bank','scout-3')
