from worktest import *
import steps as sq, room
from housing import leave,held
def paper(w,filter,expect,N):
 a=inv(w,filter,'found')
 assert any('read plan' in row for row in a),a[-13:]
 b=show(w,'tap Enter;wait .19','proof-plan')
 print(w, b[4:21],flush=True)
 assert expect in ' '.join(b)
 ii=next(i for i,t in enumerate(b) if 'Door north' in t and 'Door east' in t)
 rows=[t.replace(' ','') for t in b[ii+1:ii+N+1]]
 assert len(rows)==N and rows[-1]=='#'*(N*2) and all(len(t)==N*2 for t in rows)
 leave(w)
def again(w,saved,term,expect,N):
 launch(w,saved)
 paper(w,term,expect,N)
 saveclose(w,w+'-after')
 assert summary(saved)==summary(w+'-after')
def partial(w):
 rows=counter(w,'buy-ready',False)
 quick(w,'buy-paper','tap Enter','5 drams')
 quick(w,'get-paper','tap Y;wait .26')
 show(w,'tap Escape;wait .3')
 paper(w,'workroom','Missing from pack  47 lb',5)
 saveclose(w,w+'-paid')
def work(w,saved,bench):
 sq.openat(w,saved)
 assert 'bench='+bench+'@' in held(w) and '17671-SteamCondenserx1' in held(w)
 assert 'IronSpike' not in held(w)
 if saved=='made-tool':
  assert room.panels(w)==26 and 'box=17656 at=33,13 holds= door=' in held(w)
  sq.courtyard(w)
  sq.move(w,0,-1);sq.turnDoor(w,"W","close","close");sq.move(w,0,0)
  sq.sky(w,'S','revisit','Walls enclose')
 else:assert '17602-FireClayx1' in held(w) and '17601-IronSpike' not in held(w)
 n.step(w,'scene returned')
 saveclose(w,w+'-done')
if __name__=='__main__':
 again('fullpack','bring-paid','workroom','All parts in your pack.',5)
 again('hutpack','../HousingPlan20261217/final-purchase','trail','Missing from pack',4)
 partial('shortpack')
 work('benchreturn','made-tool','17670')
 work('originalreturn','original-made','17600')
