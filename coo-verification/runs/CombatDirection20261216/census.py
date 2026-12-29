from pathlib import Path
import csv
def read(n):
 return list(csv.DictReader(Path(n+'.tsv').read_text().splitlines(),delimiter='\t'))
old,new=map(read,['before','after'])
assert len(old)==len(new)==6
for a,b in zip(old,new):
 assert (a['zone'],a['seed'])==(b['zone'],b['seed'])
 print(b['seed'],b['family'],a['disposition'],b['disposition'],[k for k in a if a[k]!=b[k]])
 if b['family']=='TrappersStore' and b['seed']!='1':
  assert (a['disposition'],b['disposition'])==('1','2')
  print(*[b[k] for k in ('creaturesBefore','creaturesAfter','stockPreserved','depletion')])
 else:assert a['disposition']==b['disposition']
