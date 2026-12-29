from reply import *
from field import capture
farmer='../AffordableTrade20261214/paid-for-seeds'
def trial(w,src,cmd):
 with session(w,src) as j:
  a=state(w);(r/w/'initial.txt').write_text(a)
  print(w,place(a),[l[:190] for l in a.splitlines() if 'HotbarLedger' in l],flush=True)
  capture_scene(w,'before')
  b=act(w,cmd+';wait 1.1','trial',True);print(place(b),mode(b),brief(b)[-6:],flush=True)
  if mode(b)!='Normal':capture(w,'ask')
if __name__=='__main__':trial('old-farmer',farmer,'tap Digit2;wait .23;watch;tap Numpad6')
