from caravan_helpers import *
from route_walk import route_steps
s=call('brace-combat-state')
if s['zone']=='Overworld.4.4.0':
    keys('LeftShift+Comma')
    a=call('current')
    assert a['zone']=='WorldMap' and (a['x'],a['y'])==(34,7),a
    keys(*(['Numpad3']+['DownArrow']*5))
    a=call('current')
    assert a['zone']=='WorldMap' and (a['x'],a['y'])==(35,13),a
    keys('LeftShift+Period')
for attempt in range(20):
    s=call('brace-combat-state','slam-approach-'+str(attempt))
    assert s['zone']=='Overworld.5.10.0' and any(e['id']=='31000' for e in s['worn']) and s['hp']>=24,s
    f=s['focus']; g=call('grid')
    x,y=s['x'],s['y']; ax,ay=f['x'],f['y']
    distance=max(abs(x-ax),abs(y-ay))
    def is_dry(q):
        i,j=q
        return 0<=j<len(g['rows']) and 0<=i<len(g['rows'][j]) and g['rows'][j][i] in '.@'
    sign=lambda v:(v>0)-(v<0)
    vx,vy=sign(x-ax),sign(y-ay)
    open_count=sum(is_dry((x+vx*n,y+vy*n)) for n in range(1,4))
    print(attempt,(x,y),(ax,ay),s['hp'],f['cd'],distance,open_count,flush=True)
    if distance in (1,2) and f['cd']==0 and open_count>=2 and not s['stun'] and f['visible']:
        keep('SlamReady')
        break
    assert f['cd']==0 and not s['stun'],s
    ring=2 if distance>=3 else 1
    goals={(ax+dx,ay+dy) for dx in range(-ring,ring+1) for dy in range(-ring,ring+1)
        if max(abs(dx),abs(dy))==ring and is_dry((ax+dx,ay+dy))
        and all(is_dry((ax+dx+sign(dx)*n,ay+dy+sign(dy)*n)) for n in (1,2))}
    path=route_steps((x,y),goals,g['rows'])
    keys(*path[:(5 if distance>12 else 2 if distance>5 else 1)])
else: raise RuntimeError('Could not establish a normal open approach')
