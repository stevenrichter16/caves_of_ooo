from proofs import *
import re
def after(j):
 head=(r/j/'reply.txt').read_text().splitlines()
 txt=(r/j/'result.txt').read_text()
 logs=[l[5:] for l in txt.splitlines() if l.startswith("log: ")]
 print(j,head[-1].split(' # ')[-1],flush=True)
 assert head[0].startswith('3610 ') and head[-1].startswith('3620 '),head
 for line in logs:
  if any(k in line for k in ['Retort','killed','misses','Rejoinder','XP','lash back','chill bites']):print(' ',line)
 return logs,head
a,old=after('old-shop')
assert a.index('Your flames lash back at sari-snake!')>a.index('You gain 21 XP.')
b,both=after('old-both')
assert '14 heatres=100' in both[0] and '11 heatres=100' in both[-1] and 'Your flames lash back at sari-snake!' in b
for j in ['paid1','immune','paid2','dual','paid3','reverse','paid7']:
 w='end-'+j
 if not (r/w/'result.txt').exists():continue
 ls,lines=after(w)
 assert not any('flames lash back' in l or 'chill bites' in l for l in ls)
 if j.startswith('paid'):
  assert lines[0]==old[0]
 if j=='immune' and any('southeast) misses' in x for x in ls):
  assert '11 heatres=100' in lines[-1]
  assert any('Scorch Retort deals no damage to sari-snake (southeast)' in x for x in ls)
  assert any('Frost Retort hits sari-snake (southeast) for 3 damage' in x for x in ls)
 if 'sari-snake (south) is killed by you!' in ls:
  assert ls.count('You gain 21 XP.')==1
  k=ls.index('sari-snake (south) is killed by you!')
  for x in ls[k+1:]:
   if 'misses you' in x:break
   assert 'Retort' not in x
 k='again-'+w
 if (r/(k+'.log')).exists() and 'reloaded' in (r/(k+'.log')).read_text():
  assert compare(w+'-save')==compare(k+'-saved')
  assert frame((r/w/'result.txt').read_text())==frame((r/k/'before.txt').read_text())
  assert lines[-1]==(r/k/'reply.txt').read_text().strip()
  print(' reloaded')
