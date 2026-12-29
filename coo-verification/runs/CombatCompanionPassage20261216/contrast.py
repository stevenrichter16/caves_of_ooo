from passage import *
def check(w,src,issue,wait):
 start(w,'../CombatOrders20261216/'+src+'-save')
 try:
  shot(w,'initial','wait .2')
  if issue:
   rows=ask(w,'orders','Numpad6')
   shot(w,'stay','tap '+n.key(rows,'stay here')+';wait .25')
  shot(w,'bump','tap Numpad6;wait .2')
  if not state(w).startswith('input=Normal'): return
  rows=ask(w,'instant','Numpad6')
  shot(w,'escape','tap Escape;wait .22',False)
  if wait:
   shot(w,'wait','tap Period;wait .45')
   ask(w,'later','Numpad6')
 finally:n.step(w,'quit')
if __name__=='__main__':check(sys.argv[1],sys.argv[2],sys.argv[2]=='cast',True)
