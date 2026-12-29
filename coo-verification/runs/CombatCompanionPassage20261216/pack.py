from verify import *
with session('pack','../CombatOrders20261216/stay-save'):
 w='pack'
 o=rec(w,'initial','wait .14');assert o.startswith('2280') and 'stay=True top=FollowLeaderGoal target= focus= ' in o
 a,s=prompt(w,'choices','Numpad6')
 rows=next(t for t in s.splitlines() if t.startswith('forge menu')).split(' | ')
 idx=next(i for i,p in enumerate(rows) if 'CompanionPack=' in p)
 n.step(w,'rep '+str(idx)+' Down;wait .26')
 capture(w,'selected')
 print((r/w/'selected.labels.txt').read_text().splitlines()[-8:],flush=True)
 z,obs=act(w,'inspected','tap Enter;wait .34')
 capture(w,'pack-view');print(z[:264],flush=True)
 assert obs==o
 assert 'companion pack' in (r/w/'pack-view.labels.txt').read_text().lower()
