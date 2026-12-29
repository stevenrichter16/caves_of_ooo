from housing import *
initial='../HousingPanel20261216/quiet-yard'
def sample(w,label,keys='pantry'):
 step(w,keys)
 (r/w/(label+'.txt')).write_text(state(w))
 print(label,held(w).split(' pack=')[0],held(w).split('holds=')[-1][-236:],flush=True)
def menu(w,d,label):
 rows=n.cm(w,d,label)
 print(label,[x for x in rows if 1<len(x)<85][-18:],flush=True)
 return rows
def choose(w,rows,name,label):
 key=n.key(rows,name)
 sample(w,label,'tap '+key)
 if state(w).startswith('input=Normal'):return []
 b=n.snap(w,label+'-after')
 print([x for x in b if 1<len(x)<85][-13:],flush=True)
 return b
def put(w,which='hinged timber door'):
 a=menu(w,'W','build')
 b=choose(w,a,'set down','setdown')
 if b:choose(w,b,which,'place')
 print(held(w),flush=True)
def make(w,startitem='cord'):
 start(w,initial)
 ls=finding(w,startitem,'cord')
 print(held(w),flush=True)
 n.cmd(r/'play.py','pick',w,'Craft with')
 a=read(w,'choice')
 assert 'SELECTED RECIPE' in a
 print(a[:a.index('SELECTED RECIPE')][-28:],flush=True)
 return a
def pickdoor(w,action='tap Down'):
 for i in range(9):
  a=read(w,'read'+str(i),action if i else '')
  if 'hinged timber door' in a[a.index('SELECTED RECIPE')+1].lower():break
 assert 'hinged timber door' in a[a.index('SELECTED RECIPE')+1].lower()
 capture(w,'door-recipe')
 print(a[a.index('SELECTED RECIPE'):][:25])
 paid(w)
 assert 'HingedTimberDoorx1' in held(w) and 'KnotflaxCordx1' in held(w) and 'SalvagedTimberx3' in held(w)
 leave(w)
 n.archive(w,'loose-'+w)
 sample(w,'packed')
def turnDoor(w,d,name,label):
 choose(w,menu(w,d,label+'-options'),name+' door',label)
 print([s for s in state(w).splitlines() if s.startswith('log:')][-2:],flush=True)
def walk(w,d,goal,label):
 sample(w,label,'tap '+d)
 assert 'pos='+goal+' ' in held(w),held(w)[-330:]
