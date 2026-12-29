from pact import *
seed='../CombatTruce20261216/real-claim'
def mark(w,tag,key='',pic=True):
 if key:n.step(w,key+';wait .28')
 o=readout(w,tag,pic)
 s=state(w)
 print(' ',[x for x in s.splitlines() if x.startswith(('log:','focus='))][-3:],flush=True)
 return o
def scene(w,kind,save=seed):
 with entered(w,save):
  o=mark(w,'resume','watch',False)
  if kind=='wait':
   mark(w,'look','tap L;rep 2 Numpad1');mark(w,'snake','rep 2 A',False)
   mark(w,'pursuer','rep 2 A',False);clear(w)
  elif kind=='leave':
   mark(w,'leave','tap W;wait .8',False);clear(w)
   mark(w,'back','tap S;wait .85');clear(w)
   n.archive(w,w+'-return')
  elif kind=='resume':n.archive(w,w+'-kept');return
  for i in range(1,9):
   k={'step':['Numpad1','A','Numpad1'],'away':['D','D','D','D']}.get(kind,[])
   o=mark(w,'turn'+str(i),'tap '+(k[i-1] if i<=len(k) else 'Period'),i in [1,3,6])
   if state(w).startswith('input=Announcement'):clear(w)
   if not state(w).startswith('input=Normal'):break
   if i in (3,8):n.archive(w,w+'-'+str(i))
if __name__=='__main__':scene(*sys.argv[1:])
