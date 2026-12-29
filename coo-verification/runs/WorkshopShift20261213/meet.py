import os,re,sys,subprocess
from pathlib import Path
folder=Path(sys.argv[1]); who=sys.argv[2]
env={**os.environ,'COO_KEYS':str(folder)}
def send(seq):
 subprocess.run(['bash','Tools/PlayHarness/keys.sh',seq],env=env,stdout=subprocess.DEVNULL,check=True)
if 'input=WorldActionMenuOpen' in (folder/'state.txt').read_text().splitlines()[0]:send('tap Escape')
for step in range(45):
 text=(folder/'state.txt').read_text()
 who_line=next((l for l in text.splitlines() if l.startswith("see: ")),'')
 m=re.search(re.escape(who)+r' (\d+),(\d+)',who_line,re.I)
 if not m: print('out of sight',who_line); break
 x,y=map(int,re.search(r' at=(\d+),(\d+) tick=',text).groups()); xx,yy=map(int,m.groups())
 dirs={(-1,-1):'Numpad7',(0,-1):'Up',(1,-1):'Numpad9',(-1,0):'Left',(1,0):'Right',(-1,1):'Numpad1',(0,1):'Down',(1,1):'Numpad3',(0,0):'Period'}
 if max(abs(xx-x),abs(yy-y))<=1:
  send('tap c; tap '+dirs[(xx-x,yy-y)]+'; shot met-person')
  print('met',who,x,y,xx,yy);break
 candidates=[(xx+dx,yy+dy) for dx,dy in dirs if (dx,dy)!=(0,0)]
 dest=min(candidates,key=lambda xy: max(abs(xy[0]-x),abs(xy[1]-y)))
 subprocess.run(['python3',str(folder.parent/'walk-visible.py'),str(folder),str(dest[0]),str(dest[1])],stdout=subprocess.DEVNULL,check=True)
 after=(folder/'state.txt').read_text()
 if after.splitlines()[1]==text.splitlines()[1]:print('no movement',dest);break
