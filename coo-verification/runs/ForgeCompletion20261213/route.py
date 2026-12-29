from pathlib import Path
import sys
source=Path.home()/'coo-verification/runs/LedgerSecondPatch20261213/walk.py'
text=source.read_text()
start=text.index('start=cells[pid];goal=')
routes=[]
for dx,dy,key in [(1,0,'A'),(-1,0,'D'),(0,1,'W'),(0,-1,'S'),(1,-1,'Numpad1'),(-1,-1,'Numpad3'),(1,1,'Numpad7'),(-1,1,'Numpad9')]:
 import contextlib,io
 sys.argv=[str(source),str(Path(__file__).parent/'original-copy'),str(35+dx),str(5+dy)]
 out=io.StringIO();err=io.StringIO()
 with contextlib.redirect_stdout(out),contextlib.redirect_stderr(err):exec(text,{})
 if 'No path' not in err.getvalue():
  import re
  steps=out.getvalue().strip();routes.append((sum(int(x) for x in re.findall(r'rep (\d+)',steps)),(35+dx,5+dy),steps,key))
print(sorted(routes)[:3])
