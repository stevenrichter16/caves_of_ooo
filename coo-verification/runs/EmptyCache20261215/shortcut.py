from basket import *
def show(where):
 a=read(r/where);q=a['pid'];print(where,a['metadata']['ActiveZoneID'],a['metadata']['Turn'],a['cells'][q],a['metadata']['HPSummary'],'geckos',len(entities(a,'PrickleBrowGecko')),flush=True)
def trial(w,moves,key):
 s='../NestReturn20261215/bank-around-past'
 start(w,s)
 try:
  show(s)
  if moves!='none':n.step(w,moves+';wait 0.3')
  n.archive(w,w+'-depart');show(w+'-depart')
  n.step(w,'tap LeftShift '+key+';wait 3.35')
  print(state(w)[:91],flush=True);print([ln for ln in state(w).splitlines() if ln.startswith('log:')][-6:],flush=True)
  if state(w).startswith('input=Normal'):
   n.archive(w,w+'-result');show(w+'-result')
 finally:n.step(w,'quit')
if __name__=='__main__':trial(*args[1:])
