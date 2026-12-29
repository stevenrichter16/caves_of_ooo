from settle import *
from field import *
w='shop-open';start(w,'after-vine');a=read(n.cur);wall=next(t for t in entities(a,'VineWall') if t[1]==(22,7));d=approach(w,wall[0])
for i in range(15):
 rows=n.cm(w,d,'hedge-'+str(i));br=next((t for t in rows if t=='break'),None)
 if not br:close(w);break
 n.pick(w,rows,br);print(state(w).splitlines()[:2], [x for x in state(w).splitlines() if x.startswith('log:')][-3:],flush=True)
 if not state(w).startswith('input=Normal'):
  print(n.snap(w,'break-preview'),flush=True);close(w);break
 n.step(w,'tap F5;wait 0.16');a=read(n.cur)
 if not any(pos==(22,7) and i==wall[0] for i,pos,b in entities(a,'VineWall')):print('vine cleared',i+1,flush=True);break
a=snap_save(w,'open-vine');print('same wall',any(pos==(22,7) and i==wall[0] for i,pos,b in entities(a,'VineWall')),flush=True)
if not any(pos==(22,7) and i==wall[0] for i,pos,b in entities(a,'VineWall')):
 rows=merchant(w, '52799');print('opened',rows[:42],flush=True);capture(w,'inside-the-armor-shop');buy(w,'chain mail','mail');n.archive(w,'mail-purchased')
n.step(w,'quit')
