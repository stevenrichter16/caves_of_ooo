from proof import *
def run(w,key):
 with session(w,'../PeatWater20261215/reedbank-drank'):
  a=act(w,'wait .15','arrive')
  assert 'at=16,12' in a
  for i,k in enumerate([key,'Period','Numpad3' if key=='Numpad7' else 'Numpad6','Period']):
   z=act(w,'tap '+k+';wait .27','after'+str(i))
   print([s for s in z.splitlines() if s.startswith("log:")][-4:],flush=True)
   if mode(z)!='Normal':return
  log(w)
if __name__=='__main__':run(sys.argv[1],sys.argv[2])
