from panel import *
from count import summary
import time,traceback,sys
# Only the private traveler in the Sill world is used by this script.
P='TimberWallPanel';D='HingedTimberDoor';A='CampAwning';B='CampBox';T='TrailHutPlan'
def act(w,c,tag,*words):
 a=show(w,c,tag)
 print(tag,a[-8:],flush=True)
 for word in words:assert word in '\n'.join(a),(word,a[-28:])
 return a
def bill(w,case):
 seed=src if case!='part' else '../HousingPanelsOrder20261217/match-exact-continued'
 launch(w,seed)
 if case=='frame':show(w,'budget 500 9')
 if case=='whole':show(w,'budget 500 41')
 if case=='own':show(w,'budget 500 37')
 if case=='part':show(w,'budget 430 32')
 rows=merchant(w,startAt=None)
 print('initial',rows[49:69])
 if case=='part':
  mark(w,rows)
  act(w,'tap P','remaining','250 drams','+28 lb')
  act(w,'tap Right','proof-part','Partial order','Edit partial order','278 drams','+32 lb')
  act(w,'tap Enter;tap O','partial-pay','4 × timber wall panel','camp box','shade awning','Yes, confirm','278 drams')
  act(w,'tap Y;wait .22','paid')
 elif case=='whole':
  mark(w,rows)
  act(w,'pad West','missing','320 drams')
  act(w,'pad DpadRight','proof-whole','348 drams','+41 lb','106 lb')
  act(w,'pad South;pad West','full-review','348 drams','11 × timber wall panel','Yes, confirm')
  act(w,'pad South;wait .26','paid')
 elif case=='own':
  mark(w,rows)
  act(w,'tap Enter','sheet','5 drams','Buy item')
  a=act(w,'tap Y;wait .24;tap Tab;rep 17 Down','mine','trail hut plan')
  print(a[-14:])
  act(w,'tap P','owned','320 drams','+37 lb')
  act(w,'tap Enter;tap O','owned-bill','7 × timber wall panel','Yes, confirm')
  act(w,'tap Y;wait .2','paid')
 elif case=='frame':
  act(w,'cook-click Order parts','proof-over','320 drams','28 lb over')
  act(w,'cook-click Edit order;cook-click Offer','too-heavy','Edit offer','28 lb over')
  act(w,'cook-click Edit offer;less-click camp box','box-off','229 drams','7 / 11')
  act(w,'less-click shade awning','proof-frame','70 drams','74 lb')
  act(w,'cook-click Offer','bill','7 × timber wall panel','1 × hinged timber door','Yes, confirm')
  act(w,'cook-click Yes, confirm;wait .22','paid')
 elif case=='swap':
  k=index(rows,'camp bench',False)
  mark(w,rows)
  act(w,'tap P','proof-missing','320 drams','318 drams short','+37 lb')
  act(w,'tap Escape;tap P;tap Enter;tap Up;tap Left;tap Up;tap Left;tap Tab;tap Enter;rep 5 Down;tap Enter;rep %d Down;tap Enter;tap O'%(k-5),'proof-swap','Give 70   Take 70   Even.','1 × camp bench','49 lb','Yes, confirm')
  act(w,'tap Y;wait .24','paid')
 else: raise RuntimeError('Unknown')
 cash={'frame':430,'whole':152,'own':175,'part':152,'swap':2}[case]
 assert 'drams='+str(cash) in state(w),state(w)[:310]
 show(w,'tap Escape;wait .25');n.archive(w,w+'-paid');finish(w)
 confirm(w,case)
def confirm(w,case):
 a=summary(w+'-paid');print(case,'paid',a,flush=True)
 want=dict(swap=(2,321,11,1,0,0,0),whole=(152,669,15,1,1,1,0),frame=(430,391,11,1,0,0,0),own=(175,646,11,1,1,1,1),part=(152,669,15,1,1,1,0))
 actual=tuple([a[e]['drams'] for e in ['player','seller']]+[sum(q for b,q in a['player']['held'].values() if b==bp) for bp in [P,D,A,B,T]])
 assert actual==want[case],actual
 assert len(a['player']['held'].keys() & a['seller']['held'].keys())==0
 assert sum(q for b,q in a['seller']['held'].values() if b==T)==(0 if case=='own' else 1)
 launch(w+'-reopen',w+'-paid');n.archive(w+'-reopen',w+'-again');finish(w+'-reopen')
 assert summary(w+'-again')==a
 print(w,'verified cash, all direct physical IDs, counts, no shared ID and matched Continue',actual,flush=True)
if __name__=='__main__':
 names=sys.argv[1:]
 for name in names:bill(name,name.split('-')[-1])
