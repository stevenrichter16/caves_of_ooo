import csv, statistics as s
from pathlib import Path
for loc in ['ivoryBefore','ivoryFinal']:
 p=Path(loc)
 rows=[row for row in csv.DictReader((p/'costs.csv').open()) if row['ms']!='ms']
 for tag,sample in [('steps',rows[:8]),('impacts',rows[8:42]),('break',rows[42:])]:
  if not sample:continue
  print(loc,tag,len(sample),sum(int(r['full']) for r in sample),*[round(s.mean(float(r[k]) for r in sample),3) for k in ['cells','writes','ms']])
 for line in (p/'passes.txt').read_text().splitlines():print(line.split('unityFrames=')[1].split('fogMs')[0])
for stage in 'chamber cache face strike flake split openFace last breach gap'.split():
 files=[Path(n+'/'+stage+'.txt') for n in ['ivoryBefore','ivoryFinal']]
 a,b=[q.read_text().splitlines() for q in files]
 print(stage,len(a),len(b),len(set(a)^set(b)))
