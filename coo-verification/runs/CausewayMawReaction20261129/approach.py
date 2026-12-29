from prepare import *
from collections import deque
from walk import DIRECTIONS

def hidden_walk():
    goal=(15,19)
    for segment in range(10):
        g=call('hidden-grid')
        start=(g['x'],g['y'])
        if start==goal:return
        lines=g['rows']; queue=deque([(start,[])])
        seen={start}
        while queue:
            (x,y),path=queue.popleft()
            if (x,y)==goal:break
            for dx,dy,key in DIRECTIONS:
                nx,ny=x+dx,y+dy
                if (nx,ny) in seen or not(0<=ny<len(lines) and 0<=nx<len(lines[ny])) or lines[ny][nx] not in '.':continue
                if dx and dy and lines[y][nx]=='#' and lines[ny][x]=='#':continue
                seen.add((nx,ny))
                queue.append(((nx,ny),path+[key]))
        else:raise RuntimeError(('no dry occluded route',start,goal))
        keys(*path[:14])
        s=state(f'hidden-approach-{segment}')
        t=next(i for i in s['local'] if i['BlueprintName']=='MawToad')
        assert (t['x'],t['y'])==(13,19) and t['target'] is None and t['hp']==22 and s['hp']>8,s
    raise RuntimeError('Path not reached')
