from probe import *
def case(w,src,keys,save=False):
 start(w,src)
 try:
  st=state(w);show(st)
  for j,k in enumerate(keys):
   s=shot(w,k+';wait 0.45','b'+str(j));show(s)
   print(next((x[:235] for x in s.splitlines() if x.startswith('see:')),''),flush=True)
  if save:n.archive(w,w+'-out')
 finally:n.step(w,'quit')
if __name__=='__main__':
 case('old-east','marsh-out',['tap Digit4;wait 0.22;tap D'])
 case('old-west','marsh-out',['tap Digit4;wait 0.22;tap Numpad1'])
 case('old-range',seed,['rep 2 Numpad1;rep 1 S','tap Digit4;wait 0.23;tap Numpad1'])
