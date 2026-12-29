from landplay import *
from field import read
base='../CareVessel20261213/porter-one-dose'
def detail(a):
 print(place(a),[l for l in a.splitlines() if l.startswith(('actor: Brinna','actor: workshop','log: Brinna','log: workshop','log: You must','log: You cannot'))][-6:],flush=True)
def moveTo(w,x,y,label):
 n.archive(w,w+'-'+label)
 cmd=n.cmd(r/'walk.py', r/(w+'-'+label),x,y).strip()
 print(cmd,flush=True)
 if cmd:detail(act(w,cmd+';wait .56',label))
def meet(w):
 with session(w,base) as j:
  a=state(w);detail(a)
  moveTo(w,56,7,'far')
  for k in range(5):
   a=state(w);d=re.search(r'actor: Brinna .*? at (\d+),(\d+) HP',a)
   if not d:break
   at=tuple(map(int,re.search(r'at=(\d+),(\d+)',place(a)).groups()))
   dx=int(d[1])-at[0];dy=int(d[2])-at[1]
   if max(abs(dx),abs(dy))<=1:break
   delta=3*(1 if dy<0 else -1 if dy>0 else 0)+(1 if dx>0 else -1 if dx<0 else 0)
   detail(act(w,'tap Numpad'+str(5+delta),'adjust'+str(k)))
  if not d or max(abs(dx),abs(dy))>1:return
  directions='Numpad'+str(5+dx-3*dy)
  n.archive(w,w+'-smith')
  a=act(w,'tap C;tap '+directions+';wait .38','ask')
  rows=n.snap(w,'menu');print(rows[:10],flush=True)
  n.step(w,'tap '+n.key(rows,'arrange pickup')+';wait .35')
  terms=n.snap(w,'terms');print(terms[:13],flush=True)
  a=act(w,'tap '+n.key(terms,'send 3 fire-moss')+';wait .56','booked');detail(a)
  if mode(a)!='Normal':return
  moveTo(w,61,10,'afterbook')
  moveTo(w,63,16,'following')
  n.archive(w,w+'-met')
  detail(state(w))
if __name__=='__main__':meet(sys.argv[1])
