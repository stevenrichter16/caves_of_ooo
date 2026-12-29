from proof import *
def after(w,fromname):
 with session(w,fromname+'-save'):
  z=confirm(w,fromname)
  if fromname!='single':return
  a=obs(w,'tap C;wait .18;tap Numpad6;wait .31','offer')
  capture(w,'choice')
  x=obs(w,'tap G;wait .3','pickup')
  if mode(x)=='PickupOpen':
   capture(w,'pick')
   x=obs(w,'tap Enter;wait .45','take')
   assert 'ground=5071/Dagger' in line(w,'continued')
   assert 'dagger (x2)' not in packline(z) and 'dagger (x2)' in packline(x)
   assert '2708/Dagger' in line(w,'take').split(' actor=5070/')[0] and 'tick=517' in x
   assert 'ground=5071' not in line(w,'take')
   commit(w,'take',x);log(w)
  else: print('check',mode(x),flush=True)
if __name__=='__main__':after(sys.argv[1],sys.argv[2])
