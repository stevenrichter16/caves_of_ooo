from pathlib import Path
import math, re
import sys
session = Path(sys.argv[1])
for take, arrow in [(4,'Right'),(6,'Up')]:
 d=session/f'take-{take}'
 def rows(name): return (d/(name+'.tsv')).read_text(encoding='utf-8-sig').splitlines()
 assert rows('keys')==[f'27 {arrow}Arrow']
 assert len(rows('time'))==150 and all(abs(float(s.split()[-1])-1/60)<1e-6 for s in rows('time'))
 trace={int(l.split()[0]):l for l in rows('trace')}
 def cue(k): return min(f for f,line in trace.items() if k in line)
 def depth(f):return float(trace[f].split()[5])
 def edge(f):return tuple(map(float,re.findall(r'\(([-.0-9]+), ([-.0-9]+)\)',trace[f])[0]))
 first=min(trace)
 strike=cue('hatchet_hit_flesh')
 seated=min(f for f in trace if depth(f)>1.84)
 pull=cue('hatchet_release_flesh')
 clear=min(f for f in trace if f>pull and depth(f)==0)
 print(arrow, 'start',first,'strike',strike,'seat',seated,'pull',pull,'clear',clear,'end',max(trace)+1,flush=True)
 assert (first,strike,seated,pull,clear,max(trace)+1)==(27,35,38,47,53,68)
 assert list(trace)==list(range(27,68))
 assert rows('swing')==[str(f)+' Hatchet' for f in trace]
 assert all(depth(f)==0 for f in trace if f<strike or f>=clear)
 assert abs((pull-seated)/60-1.2*.45*.60/.70/3)<1/60
 assert all(depth(f)==depth(seated) and edge(f)==edge(seated) for f in range(seated,pull))
 assert len({tuple(trace[f].split()[16:18]) for f in range(strike,clear)})==1
 assert math.dist(edge(seated),edge(clear+3))>7
 assert 'cleave_flesh' not in str(trace)
 print('Pinned',pull-seated,'frames',edge(seated),'then',edge(clear+3))


 windup=.45*.60/.70/3
 for frame,row in trace.items():
  t=(frame-first)/60
  assert abs(float(row.split()[1]) - (t + 2*min(t,windup)))<.000002, frame
 assert abs((strike-first)/60 - windup)<1/60
