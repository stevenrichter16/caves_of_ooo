import re,runpy
from drive import *
f=runpy.run_path(str(r/'finish-play.py'));w='travel-with-tonic'
for n in range(18):
 st=(r/w/'state.txt').read_text()
 line=re.search(r'^zone=.*',st,re.M).group()
 print(line,flush=True)
 hp=int(re.search(r' hp=(\d+)',line).group(1))
 if 0<hp<=36:break
 if hp==0:raise ValueError("traveler down")
 x,y=map(int,re.search(r'at=(\d+),(\d+)',line).groups())
 # Walk toward the market beyond the village square. Wait between sightings.
 if (x,y)!=(52,19) and n%3!=2:
  text=cmd(r/'visible.py',r/w,'52','19');print(text.strip(),flush=True)
  if 'from ' not in text:step(w,'rep 3 Period')
 else:step(w,'rep 4 Period')
else:raise RuntimeError('still healthy on first walk')
archive(w,'hurt-with-brew')
s=f['open_food'](w,'mending tonic');print(s.split('item menu')[-1][:450],flush=True)
