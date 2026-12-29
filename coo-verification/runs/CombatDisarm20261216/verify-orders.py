from match import *
def record(w,tag):return (r/w/(tag+'.order')).read_text().strip()
def at(w,tag,expected):
 a=record(w,tag);assert all(x in a for x in expected),(tag,a,expected)
def agree(w,current,label):
 s=record(w,label)
 assert mode(current)=='Normal'
 n.archive(w,w+'-save')
 (r/w/'saved.order').write_text(s+'\n');(r/w/'saved.txt').write_text(current)
def resumed(j,source):
 z=obs(j,'wait .22','continued',True)
 a,b=record(source,'saved'),record(j,'continued')
 before=(r/source/'saved.txt').read_text()
 assert snapshots(before)==snapshots(z),(snapshots(before),snapshots(z))
 assert a==b,(a,b)
 n.archive(j,j+'-resaved')
 assert check(source+'-save')==check(j+'-resaved')
 (r/j/'match.txt').write_text('Continue matched combatants, party, current goal, target, pending defense, age, HP, location, tick, carried inventory and equipment.\n')
 return z
def chase(w):
 with session(w,'recruit-save') as j:
  a=obs(j,'arrival 41 9 6','setup')
  s=obs(j,'tap Digit5;wait .25;tap Numpad6','cast',True)
  at(w,'cast',['2280 player=37,9/40','10070=38,9/13','stay=False top=KillGoal target=12619'])
  agree(w,s,'cast')
def midway(w,seed,kind):
 with session(w,seed+'-save') as j:
  s=resumed(w,seed)
  a=order(w,'command',face(w,s),kind,'stay here',True)
  assert snapshots(s)==snapshots(a)
  if kind=='cancel':
   at(w,'command',['stay=False top=KillGoal'])
   b=obs(w,'tap Period','pursuit',True)
   at(w,'pursuit',['10070=39,9/13','stay=False top=KillGoal'])
  else:
   at(w,'command',['stay=True top=KillGoal'])
   assert any('fight back' in l for l in brief(a)),brief(a)
   agree(w,a,'command')
   b=obs(w,'tap Period;tap Period','held',True)
   at(w,'held',['2300 player=37,9/40','10070=38,9/13','stay=True top=FollowLeaderGoal'])
def latch(w,seed):
 with session(w,seed+'-save') as j:
  s=resumed(w,seed)
  b=obs(w,'tap Period;tap Period','held',True)
  at(w,'held',['2300 player=37,9/40','10070=38,9/13','stay=True top=FollowLeaderGoal'])
  a=order(w,'resume',face(w,b),'pad','follow me',True)
  at(w,'resume',['stay=False top=FollowLeaderGoal'])
  assert snapshots(b)==snapshots(a)
  z=obs(w,'tap Numpad4;wait .2;tap Numpad4;wait .2;tap Numpad4','walking',True)
  assert '10070=38,9/' not in record(w,'walking')
  agree(w,z,'walking')
def early(w):
 with session(w,'recruit-save') as j:
  a=obs(w,'wait .1','ready')
  s=order(w,'early','Numpad8','mouse','stay here',True)
  assert snapshots(s)==snapshots(a)
  at(w,'early',['stay=True top=FollowLeaderGoal'])
  b=obs(w,'arrival 41 9 6;wait .34;tap Digit5;wait .32;tap Numpad6;wait .35;tap Period;tap Period','held',True)
  at(w,'held',['2300 player=37,9/40','10070=37,8/13','stay=True top=FollowLeaderGoal'])
  agree(w,b,'held')
def bitten(w):
 with session(w,'recruit-save') as j:
  s=order(w,'guard','Numpad8','keyboard','stay here',True)
  at(w,'guard',['2270 player=37,9/40','stay=True top=FollowLeaderGoal'])
  obs(w,'arrival 37 7','snake')
  for i in range(7):
   tag='bite'+str(i)
   z=obs(w,'tap Period',tag,True)
   if 'reply=12619' in record(w,tag):
    agree(w,z,tag)
    b=obs(w,'tap Period','reply',True)
    return
  raise RuntimeError('No living adjacent bite')
def answer(w,seed,depart=False):
 with session(w,seed+'-save') as j:
  a=resumed(w,seed)
  if depart: obs(w,'withdraw 41 9','withdrew',True)
  b=obs(w,'tap Period','answer',True)
  at(w,'answer',['10070=37,8/','stay=True top=FollowLeaderGoal'])
  if depart:
   at(w,'answer',['reply= age=0'])
   assert not any('Kesset Lowbank, scribe [' in l or 'scribe misses' in l for l in brief(b)),brief(b)
  agree(w,b,'answer')
def again(w,seed):
 with session(w,seed+'-save') as j:resumed(w,seed)
if __name__=='__main__':
 for name in sys.argv[1:]:
  cmd,*args=name.split(':')
  print('Run',name,flush=True)
  globals()[cmd](*args)
