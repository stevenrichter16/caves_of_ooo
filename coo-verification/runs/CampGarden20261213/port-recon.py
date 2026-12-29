from actions import *
from collections import deque,defaultdict
w='boatyard'
cur=Path.home()/'Library/Application Support/CavesOfOooPlaytests/Camp Garden/Saves'
def seek(tag,maximum=45):
 for turn in range(maximum):
  st=step(w,'tap F5;wait 0.24')
  assert st.startswith('input=Normal'), st[:180]
  d={};sys.argv=['',str(cur)];exec((r/'walk.py').read_text().split('from collections import deque')[0],d)
  cell=d['cells'];es=d['entries'];p=cell[d['pid']]
  t=next(cell[k] for k,(i,b,_) in es.items() if k in cell and i==tag)
  vecs={(1,0):'D',(-1,0):'A',(0,1):'S',(0,-1):'W',(-1,-1):'Numpad7',(-1,1):'Numpad1',(1,-1):'Numpad9',(1,1):'Numpad3'}
  if p==t or max(abs(p[0]-t[0]),abs(p[1]-t[1]))<=1:return vecs.get((t[0]-p[0],t[1]-p[1]),'Numpad5')
  blocked=set()
  for k,(i,b,raw) in es.items():
   if k not in cell or k==d['pid']:continue
   token=d['string']('Solid');pos=raw.find(token)
   if (pos>=0 and raw[pos+len(token)]==1) or b in ('MirePool','DeepWater','Water','ShallowWater'):blocked.add(cell[k])
  queue=deque([(p,[])]);seen={p};path=[]
  while queue:
   q,h=queue.popleft()
   if max(abs(q[0]-t[0]),abs(q[1]-t[1]))<=1:path=h;break
   for (dx,dy),v in vecs.items():
    x,y=q[0]+dx,q[1]+dy
    if (x,y) not in seen and (x,y) not in blocked and 0<x<79 and 0<y<24:
     seen.add((x,y));queue.append(((x,y),h+[v]))
  keys=path[:min(5,max(1,len(path)-1))]
  step(w,';'.join('tap '+v for v in keys) if keys else 'tap Period')
 raise RuntimeError(tag)
if __name__=='__main__':
 d=seek('23156');print(d,flush=True);archive(w,'by-quartermaster')
 rows=chat(w,d,'supply-counter');print(rows,flush=True)
 for i in range(3):
  pick(w,rows,'trade')
  if (r/w/'state.txt').read_text().startswith('input=TradeOpen'):break
  rows=dialog(w,'supply-again'+str(i))
 print(snap(w,'storage-stock'),flush=True)
