from pathlib import Path
from statistics import mean,median
import csv,sys
d=Path(__file__).parent
a,b=sys.argv[1:]
for n in [a,b]:
 p=d/n
 if (p/'costs.csv').exists():
  with (p/'costs.csv').open() as f: rows=list(csv.DictReader(f))
  for full in ['1','0']:
   times=[float(row['ms']) for row in rows if row['full']==full]
   if not times:continue
   print(n,'full' if full=='1' else 'inc',len(times),*[round(f(times),3) for f in [mean,median,max]],'gc',sum(int(r['gc']) for r in rows if r['full']==full))
for tag in ('spawn','bank','skim','wade','west','returnStair','third','back','returned','filled','lit','stood','underfoot','out','fight'):
 old=d/a/(tag+'.txt')
 new=d/b/(tag+'.txt')
 if not new.exists() or not old.exists():continue
 s,t=[set(path.read_text().splitlines()) for path in [old,new]]
 print(tag,len(t),'equal' if s==t else f'{len(s-t)}/{len(t-s)} different',[(r.split('|')[0],r.split('|')[4]) for r in sorted(t) if '|BrinePool|brine|' in r])
