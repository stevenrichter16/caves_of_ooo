from contextlib import redirect_stdout,redirect_stderr
import io
with redirect_stdout(io.StringIO()),redirect_stderr(io.StringIO()):
 exec(open(__file__.replace('cuts.py','survey.py')).read())
grid={}
for k,(_,bp,body) in entries.items():
 if k not in cells: continue
 if bp in ('MirePool','PeatBank','Reeds','Player','Duckboard','StoneWall','DeadTree','MawToad'):
  grid[cells[k]]=dict(MirePool='~',PeatBank='^',Reeds='!',Player='@',Duckboard='=',StoneWall='#',DeadTree='T',MawToad='F')[bp]
print(metadata['Turn'],metadata['ActiveZoneID'],cells[pid],Counter(grid.values()))
for y in range(25): print(str(y).zfill(2),''.join(grid.get((x,y),' ') for x in range(80)))
