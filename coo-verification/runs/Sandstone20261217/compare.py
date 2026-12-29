import csv,sys,statistics as stats
from pathlib import Path
d=Path(__file__).parent
for n in ['control']+sys.argv[1:]:
 p=d/n
 if not (p/'costs.csv').exists():continue
 with (p/'costs.csv').open() as f: rows=list(csv.DictReader(f))
 print(n,(p/'timing.txt').read_text().strip())
 for full in ['1','0']:
  times=[float(row['ms']) for row in rows if row['full']==full]
  if not times:continue
  print('full' if full=='1' else 'inc',len(times),*[round(f(times),3) for f in [stats.mean,stats.median,max]],'gc',sum(int(r['gc']) for r in rows if r['full']==full))
 for tag in ['spawn','rock','hitstate','chipped','splitstate','onelast','openrock','opened','way','interior','harvested']:
  s=tag+'.txt'
  if (p/s).exists() and (p/s).read_bytes()!=(d/'control'/s).read_bytes(): print('differs',s)
