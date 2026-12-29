from passage import *
import contextlib
@contextlib.contextmanager
def session(w,src):
 start(w,src)
 try:yield
 finally:n.step(w,'quit')
def act(w,name,cmd,picture=False):
 s=shot(w,name,cmd+';wait .22;read-order',picture)
 order=(r/w/'order.txt').read_text().splitlines()[-1]
 (r/w/(name+'.order')).write_text(order+'\n')
 print(name,order[:179],flush=True)
 return s,order
def rec(w,name,cmds,show=False):
 s,o=act(w,name,cmds,show)
 assert s.startswith('input=Normal'),s[:126]
 return o
def prompt(w,name,dir):
 a=ask(w,name,dir)
 s=(r/w/(name+'.txt')).read_text()
 return a,s
def closeout(w,name):
 n.archive(w,w+'-save')
 for ext in ('.txt','.order'):(r/w/('saved'+ext)).write_bytes((r/w/(name+ext)).read_bytes())
def tryit(w,kind):
 east='Numpad6';north='Numpad8'
 src={'live':'cast','legacy':'stay','wet':'cast','stay':'recruit','follow':'recruit','apart':'cast','defend':'defend','change':'cast'}[kind]
 with session(w,'../CombatOrders20261216/'+src+'-save'):
  o=rec(w,'initial','wait .2')
  dr=north if src in ('recruit','defend') else east
  if kind=='apart':
   a,m=prompt(w,'pursuit',east)
   assert 'CompanionStepAside=' not in m and 'CompanionPack=' not in m
   o=rec(w,'cancel','tap Escape')
   assert o.startswith('2280 ') and 'target=12619' in o
   o=rec(w,'detour','tap Numpad3',True)
   assert o.startswith('2290 player=38,10')
   closeout(w,'detour');return
  if kind in ('live','wet','stay','change'):
   a,m=prompt(w,'orders',dr)
   if src=='cast':assert 'CompanionStepAside=' not in m and 'target=12619' in o
   b=rec(w,'stay','aid-click' if kind=='live' else 'tap '+n.key(a,'stay here'),True)
   assert b.split()[0]==o.split()[0] and 'stay=True' in b and 'top=FollowLeaderGoal target= focus= ' in b,b
   o=b
  if kind=='change':
   a,m=prompt(w,'cancelled-hunt',east)
   o=rec(w,'resume','tap '+n.key(a,'follow me'))
   assert o.startswith('2280 ') and 'stay=False top=FollowLeaderGoal target= focus= ' in o
   o=rec(w,'walk-away','tap Numpad4;wait .3;tap Numpad4',True)
   assert 'target=12619' not in o[:158] and o.startswith('2300 player=35,9')
   closeout(w,'walk-away');return
  if kind=='wet':
   k=rec(w,'wet','wet-neighbors',True);assert k==o
  b=rec(w,'bump','tap '+dr,True);assert b==o
  bump=(r/w/'bump.txt').read_text()
  assert 'get past Kesset Lowbank' in bump
  a,m=prompt(w,'request',dr)
  assert 'CompanionPack=' in m and 'CompanionCompare|' in m
  if kind=='wet':
   assert 'CompanionStepAside=' not in m and 'Use Interact to ask them to step aside' not in bump
   o2=rec(w,'decline','tap Escape');assert o2==o
   closeout(w,'decline');return
  assert 'Use Interact to ask them to step aside' in bump and 'CompanionStepAside=' in m
  if kind in ('legacy','live'):
   assert o.startswith('2280 ') and 'stay=True top=FollowLeaderGoal target= focus= ' in o
   b=rec(w,'cancel','pad East' if kind=='legacy' else 'tap Escape');assert o==b
   a,m=prompt(w,'ask-again',dr)
  cmd={'legacy':'pad DpadDown;wait .2;pad South','stay':'aside-click'}.get(kind) or 'tap '+n.key(a,'step aside')
  b=rec(w,'clear',cmd,True)
  assert int(b.split()[0])==int(o.split()[0])+10 and 'steps aside.' in (r/w/'clear.txt').read_text()
  assert ('stay=True' in b)==(kind!='follow')
  if kind=='defend':
   closeout(w,'clear');return
  c=rec(w,'walk','tap '+dr,True)
  assert int(c.split()[0])==int(b.split()[0])+10 and ('player=37,8' if dr==north else 'player=38,9') in c
  if kind!='follow':assert b.split('10070=')[1].split('/')[0]==c.split('10070=')[1].split('/')[0]
  closeout(w,'walk')
if __name__=='__main__':tryit(*sys.argv[1:])
