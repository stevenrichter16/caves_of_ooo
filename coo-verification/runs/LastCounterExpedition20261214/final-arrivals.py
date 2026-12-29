from equip import *
from fight import foes
def inspect(w,name):
 a=snap_save(w,name);q=a['cells'][a['pid']];m=foes(a)
 print(name,q,a['metadata']['HPSummary'],m,entities(a,'SkySari'),flush=True)
 return q,m
w='revisit';start(w,'healthy-east');before=foes(read(r/'healthy-east'));q,after=inspect(w,'old-encounter-resaved');assert sorted(before)==sorted(after) and q==(40,12);n.step(w,'quit')
w='new-arrival';start(w,'accepted-before-east');travel(w,1,0);q,m=inspect(w,'new-east');assert len(m)==3 and min(max(abs(q[0]-c[0]),abs(q[1]-c[1])) for i,c,b in m)>=5
capture(w,'expedition-approach');n.step(w,'quit')
w='expedition-final';start(w,'with-supplies');wear(w,'spear');shell(w,'tap Enter');close(w);n.archive(w,'prepared-party');print([v for v in state(w).splitlines() if 'log:' in v][-4:],flush=True)
travel(w,1,0);inspect(w,'prepared-east');log(w)
