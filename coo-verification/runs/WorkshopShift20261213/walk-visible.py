"""Walk visible, passable cells using only the isolated player's controls."""
from collections import deque
from pathlib import Path
import os,re,subprocess,sys
folder=Path(sys.argv[1]); goal=tuple(map(int,sys.argv[2:4])); text=(folder/'state.txt').read_text()
x,y=map(int,re.search(r' at=(\d+),(\d+) tick=',text).groups()); start=x,y
grid={ (x+i-12,y+j-5):c for j,row in enumerate(re.findall(r'^map: (.+)$',text,re.M)) for i,c in enumerate(row)}
# Named actors and fixtures can occupy apparently open floor. Route around them.
line=next((s for s in text.splitlines() if s.startswith("see: ")), "")
for a,b in re.findall(r"(?<![0-9])(\d+),(\d+)(?![0-9])",line):
 pos=(int(a),int(b))
 if pos!=start and pos!=goal and pos in grid: grid[pos]="#"
dirs=[(-1,0,'Left'),(1,0,'Right'),(0,-1,'Up'),(0,1,'Down'),(-1,-1,'Numpad7'),(1,-1,'Numpad9'),(-1,1,'Numpad1'),(1,1,'Numpad3')]
q=deque([(start,[])]); seen={start}; choices=[]
while q:
 (px,py),steps=q.popleft()
 dist=max(abs(px-goal[0]),abs(py-goal[1]))
 choices.append((dist,len(steps),steps,(px,py)))
 if dist==0: break
 for dx,dy,key in dirs:
  pos=px+dx,py+dy
  if pos not in seen and grid.get(pos) in {'.','@'}:
   q.append((pos,steps+[key]));seen.add(pos)
_,_,steps,end=min(choices,key=lambda c:(c[0],c[1]))
cmd='; '.join('tap '+key for key in steps[:10]); prefix='tap Escape; ' if re.search(r'^input=WorldActionMenuOpen',text) else ''
if cmd:
 print('from',start,'toward',end,cmd,flush=True)
 subprocess.run(['Tools/PlayHarness/keys.sh',prefix+cmd],env={**os.environ,'COO_KEYS':str(folder)},stdout=subprocess.DEVNULL)
print((folder/'state.txt').read_text().splitlines()[1])
