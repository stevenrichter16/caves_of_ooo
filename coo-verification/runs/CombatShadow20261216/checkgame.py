from controlled import *
def check(w,keys):
 fresh=keys=='fresh'
 with entered(w,'../CombatGuest20261216/'+('live-road-return' if fresh else 'live-natural-saved')):
  if fresh:n.step(w,'tap Period;wait .37')
  a=readguest(w,'loaded',True)
  mark(w,'self','tap L')
  clear(w)
  assert a.startswith('loaded tick=4020')
  if fresh:
   assert 'Move off' in state(w)
   n.archive(w,w+'-saved')
   return
  for i,k in enumerate(keys.split(',')):
   mark(w,'turn'+str(i+1),'tap '+k)
   if 'You are dead.' in state(w):break
   if k=='D' and i==0:
    mark(w,'mark','tap L;tap A');clear(w)
   if i==1 and k=='D':
    mark(w,'clear','tap L;rep 2 A');clear(w)
    n.archive(w,w+'-saved')
  print([x for x in state(w).splitlines() if x.startswith('log:') and ('shadow' in x or 'drops out' in x or 'sky-sari hits' in x or 'dive' in x)],flush=True)
if __name__=='__main__':check(*sys.argv[1:])
