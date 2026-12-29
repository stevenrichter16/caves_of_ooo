from play_helpers import *
from caravan_helpers import keep
import heapq
directions=[(1,0,'RightArrow'),(-1,0,'LeftArrow'),(0,-1,'UpArrow'),(0,1,'DownArrow'),
             (1,-1,'Numpad9'),(-1,-1,'Numpad7'),(-1,1,'Numpad1'),(1,1,'Numpad3')]
keys('LeftShift+Comma','DownArrow','LeftShift+Period')
s=call('cart-state','fresh-cart-zone')
assert s['zone']=='Overworld.10.11.0'
print('Fresh cart zone',s['x'],s['y'],s['tick'],s['hp'],s['carts'],flush=True)
cart=next(c for c in s['carts'] if c['cut'] is False)
target=(cart['X']-1,cart['Y'])
for index in range(12):
    grid=call('grid')
    start=(grid['x'],grid['y'])
    if start==target: break
    lines=grid['rows']
    dangers=[(i,j) for j,row in enumerate(lines) for i,ch in enumerate(row) if ch=='!']
    queue=[(0,start,[])]; seen={start:0}
    while queue:
        score,(x,y),path=heapq.heappop(queue)
        if (x,y)==target: break
        if seen[(x,y)]!=score: continue
        for dx,dy,key in directions:
            nx,ny=x+dx,y+dy
            if not (0<=ny<len(lines) and 0<=nx<len(lines[ny])) or lines[ny][nx] in '#!VF~': continue
            cost=score+1+sum((7-r) for sx,sy in dangers if (r:=max(abs(nx-sx),abs(ny-sy)))<7)
            at=(nx,ny)
            if cost>=seen.get(at,1e12): continue
            seen[at]=cost
            heapq.heappush(queue,(cost,at,path+[key]))
    else:
        raise RuntimeError(('no approach',start,target))
    keys(*path[:10])
    s=call('current',f'walk-stage-{index}')
    print('walk',index,s['x'],s['y'],s['tick'],s['hp'],flush=True)
    assert s['mode']=='Normal' and s['hp']>12,s
else:
    raise RuntimeError('cart approach not found')
state=call('cart-state','at-cold-cart')
assert (state['x'],state['y'])==target
assert next(c for c in state['carts'] if c['ID']==cart['ID'])['IsVisible']
print('At cold cart',state['x'],state['y'],state['tick'],state['hp'],state['rain'],flush=True)
keep('ColdHarness')
