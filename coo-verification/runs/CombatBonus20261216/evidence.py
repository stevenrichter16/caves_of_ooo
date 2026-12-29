from proofs import *
import sys,json
from xml.etree.ElementTree import parse
from pathlib import Path
def readback(k,j):
 z=(r/k/'result.txt').read_text();q=(r/j/'before.txt').read_text()
 front=lambda t:sorted(v for v in t.splitlines() if v.startswith(('zone=','effects=','patch frame=','subject ')))
 a=front(z)
 assert a==front(q)
 c=(r/k/'charge.txt').read_text().splitlines()[-1]
 assert c==(r/j/'charge.txt').read_text().splitlines()[0]
 assert compare(k+'-save')==compare(j+'-saved')
 assert ('reloaded '+k+'-save') in (r/(j+'.log')).read_text()
 logs=[x[5:] for x in z.splitlines() if x.startswith('log: ')]
 for line in logs:
  if 'You gain' in line:assert logs.index(line)>next(h for h,v in enumerate(logs) if 'is killed' in v)
 return {'front':a,'log':logs,'state':c}
ab={}
for k in ['live-charge','live-back','live-slam','live-pound','live-alone']:
 j=('reload-' if k in ('live-charge','live-back','live-slam') else 'confirm-')+k
 if (r/(j+'.log')).exists() and ('reloaded '+k+'-save') in (r/(j+'.log')).read_text():ab[k]=readback(k,j)
if (r/'lethal.label').exists():
 k=(r/'lethal.label').read_text().strip()
 ab[k]=readback(k,'confirm-'+k)
 print('Lethal',k,ab[k]['log'][-12:])
for k,v in ab.items():print('verified',k,v['state'][:54],v['state'].split('=')[-1])
print(len(ab),'Continue matches')
assert parse(r/'final.xml').getroot().get('passed')=='1012'
(r/'verified-bonus.json').write_text(json.dumps(ab,indent=2))
