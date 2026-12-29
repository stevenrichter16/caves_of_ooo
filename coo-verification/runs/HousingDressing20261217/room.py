from hingeplay import *
import time
X,Y=45,13
D={(1,0):"D",(-1,0):"A",(0,-1):"W",(0,1):"S",(-1,-1):"Numpad7",(1,-1):"Numpad9",(-1,1):"Numpad1",(1,1):"Numpad3"}
def xy(w):return tuple(map(int,re.search(r'pos=(\d+),(\d+)',held(w)).groups()))
def now(w):return int(held(w).split()[0])
def panels(w):return held(w).count('standing=True')
def summary(w,name):
 s=held(w)
 print(name,now(w),xy(w),panels(w),re.findall(r"(?:bench|door)=\S+|at=\d+,\d+|rock=\d+|closed=\w+",s),flush=True)
def record(w,name):
 (r/w/(name+'.txt')).write_text(state(w))
 summary(w,name)
def do(w,keys):
 n.step(w,keys+';wait .13;pantry')
def send(w,a,term):
 n.step(w,'tap '+n.key(a,term)+';wait .15')
def reveal(w,d,name):
 n.step(w,'tap C;tap '+d+';wait .17')
 return n.snap(w,name+'-menu')
def startbuild(w,back):
 start(w,initial)
 do(w,'house '+back)
 record(w,'stock')
 assert '17604-TimberWallPanelx1' in held(w)
 assert held(w).count('TimberWallPanelx1')==15
 assert xy(w)==(40,12)
def lift(w,key,name):
 a=reveal(w,key,name)
 if not any("take up" in x for x in a):
  send(w,a,"manage")
  a=n.snap(w,name+'-take')
 t=now(w);do(w,'tap '+n.key(a,'take up'))
 record(w,name)
 assert now(w)==t+10
def move(w,x,y):
 x+=X;y+=Y
 u,v=xy(w);keys=[]
 while (x,y)!=(u,v):
  dx,dy=(x>u)-(x<u),(y>v)-(y<v)
  keys.append('tap '+D[dx,dy])
  u+=dx;v+=dy
 if keys:do(w,';'.join(keys))
 assert xy(w)==(x,y),(x,y,xy(w),state(w)[:274])
def place(w,x,y,dx,dy,term='timber wall panel',tag=None):
 move(w,x,y)
 dest=(X+x+dx,Y+y+dy)
 t=now(w);before=panels(w)
 d=D[dx,dy];name=tag or 'place-'+str(dest[0])+'-'+str(dest[1])
 a=reveal(w,d,name)
 if not any(term in row and 'set down' in row for row in a):
  if not any('set down' in row for row in a):
   print('refused',name,a[:29],flush=True)
   raise ValueError('no set down here')
  assert any(">>" in row and "set down" in row for row in a),a
  send(w,a,"set down")
  a=n.snap(w,name+'-choices')
  if not any(term in row for row in a):
   print('unexpected',name,a[:35],flush=True)
   raise ValueError('no '+term)
 do(w,'tap '+n.key(a,term))
 record(w,name)
 assert now(w)==t+10 and state(w).startswith("input=Normal"),state(w)[:377]
 if term=="timber wall panel":
  assert panels(w)==before+1 and ('@%d,%d standing=True'%dest) in held(w),held(w)[-245:]
def begin(w,back):
 startbuild(w,back)
 lift(w,'A','box')
 lift(w,'S','bench')
 move(w,0,0)
 record(w,'site')
 n.step(w,'scene yard')
 n.archive(w,'arrival-'+w)
def backrow(w):
 place(w,-1,1,-1,1)
 for x in range(-1,2):place(w,x,1,0,1)
 place(w,1,1,1,1)
def side(w,j,omit=False):
 for y in range(1,-2,-1):place(w,j,y,j,0)
 if not omit:place(w,j,-1,j,-1)
 place(w,j,-1,0,-1)
def finish(w):
 place(w,0,-1,0,-1,'hinged timber door','install')
 assert 'closed=False' in held(w)
 move(w,0,0)
 n.step(w,'scene shell')
 place(w,0,0,0,1,'camp bench','fitbench')
 assert f'@{X},{Y+1}' in held(w)
 n.step(w,'scene inside')
def entrance(w,back):
 assert panels(w)==(15 if back=='wood' else 10)
 move(w,0,-1)
 turnDoor(w,"W","close","close")
 assert 'closed=True' in held(w)
 move(w,0,0)
 record(w,'enclosed')
 n.step(w,'scene shut')
 rest(w,'finished-'+w)
def againroom(back):
 w=back+'back'
 start(w,'finished-'+back);do(w,'wait .1')
 record(w,'retained')
 return exitroom(w,back)
def canonical(w):
 return sorted(re.split(r' (?=panel=|bench=|door=|rock=)',held(w)))
def exitroom(w,back):
 assert canonical(w)==canonical(back),set(canonical(w))^set(canonical(back))
 move(w,0,-1)
 turnDoor(w,"W","open","open")
 move(w,0,-3)
 record(w,'out')
 move(w,0,0)
 record(w,'in')
 return w
def atwork(w):
 place(w,0,0,-1,0,'camp box','fitbox')
 a=menu(w,'A','work')
 b=choose(w,a,'make steam condenser','built')
 if b:capture(w,'destination')
 return b
def product(w,key):
 t=now(w);sample(w,'made','tap '+key)
 print([s for s in state(w).splitlines() if s.startswith('log:')][-3:],flush=True)
 assert now(w)==t+10 and 'SteamCondenser' in held(w) and 'IronSpike' not in held(w) and held(w).count('FireClayx1')==1
 n.step(w,'scene worked')
def gap(w):
 move(w,-1,-1)
 lift(w,'Numpad7','corner')
 move(w,-2,-2)
 record(w,'corner-gap')
 move(w,-3,-3)
 record(w,'outside-gap')
 move(w,-1,-1)
 record(w,'inside-gap')
 n.step(w,'scene corner-walk')
 place(w,-1,-1,-1,-1,tag='refit')
 record(w,'restored')
def shortbuild(w,benchfirst):
 start(w,'arrival-rock');do(w,'wait .15');record(w,'arrived')
 for dx in (-1,1): place(w,0,0,dx,1)
 if benchfirst:place(w,0,0,0,1,'camp bench','early')
 place(w,0,-1,0,1,'hinged timber door','shortdoor')
 move(w,0,0)
 if not benchfirst:place(w,0,0,0,1,'camp bench','late')
 move(w,0,1)
 turnDoor(w,'W','close','closed')
 n.step(w,'scene closed')
 assert 'closed=True' in held(w)
 turnDoor(w,'W','open','opened')
 move(w,0,-1)
 record(w,'out')
 n.step(w,'scene left')
 rest(w,'shed-'+w)
