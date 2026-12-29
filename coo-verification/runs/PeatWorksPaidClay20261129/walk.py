from play_helpers import *
from routes import *
import heapq
DIRECTIONS=[(1,0,'RightArrow'),(-1,0,'LeftArrow'),(0,-1,'UpArrow'),(0,1,'DownArrow'), (1,-1,'U'),(-1,-1,'Y'),(-1,1,'B'),(1,1,'N')]
def walk(x,y,label, minimum_health=14):
    for _ in range(11):
        g=call('grid'); start=(g['x'],g['y']); target=(x,y); lines=g['rows']
        if start==target: return current(label,x=x,y=y)
        def cost(i,j):
            return 1 + (9 if lines[j][i]=='~' else 0) + sum(7-r for si,sj in dangers if (r:=max(abs(i-si),abs(j-sj)))<7)
        dangers=[(i,j) for j,row in enumerate(lines) for i,c in enumerate(row) if c=='!']
        seen={start:0}; q=[(0,start,[])]
        while q:
            score,(i,j),path=heapq.heappop(q)
            if (i,j)==target: break
            if seen[(i,j)]!=score: continue
            for dx,dy,key in DIRECTIONS:
                nx,ny=i+dx,j+dy
                if not (0<=nx<len(lines[0]) and 0<=ny<len(lines)) or lines[ny][nx] in '#!VF': continue
                nd=score+cost(nx,ny)
                if nd>=seen.get((nx,ny),10**10): continue
                seen[(nx,ny)]=nd;heapq.heappush(q,(nd,(nx,ny),path+[key]))
        else: raise RuntimeError(('no path',start,target))
        group=path[:16]
        subprocess.run([sys.executable,str(ROOT/'key.py'),*group],check=True,text=True,capture_output=True)
        time.sleep((len(group)-1)*.21+.45)
        for k in range(6):
            if not call('key-job'): break
            time.sleep(.3)
        st=current(f'{label}-stage-{_}')
        assert st['mode']=='Normal' and st['hp']>minimum_health,st
    raise RuntimeError(('path incomplete',x,y))
if __name__=='__main__': walk(int(sys.argv[1]),int(sys.argv[2]),sys.argv[3])
