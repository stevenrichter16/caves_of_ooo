import runpy,sys
from pathlib import Path
d=Path(__file__).parent
globals().update({k:v for k,v in runpy.run_path(str(d/'verify-orders.py')).items() if not k.startswith('__')})
for w,cmd in [('lost-hold','keyboard'),('lost-cancel','cancel')]:
 with session(w,'cast-save') as j:
  z=resumed(w,'cast')
  a=obs(w,'withdraw 62 9','out-of-view')
  assert '12619=' not in record(w,'out-of-view')
  b=order(j,'signal',face(j,z),cmd,capture=False)
  assert snapshots(b)==snapshots(a)
  c=obs(j,'tap Period','next')
  if cmd=='keyboard':at(j,'next',['10070=38,9/13','stay=True top=FollowLeaderGoal target= '])
  else:at(j,'next',['10070=39,9/13','stay=False top=KillGoal target=12619 search=True'])
