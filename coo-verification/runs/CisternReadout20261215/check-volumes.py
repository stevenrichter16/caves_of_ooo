from cisplay import *
from browse import pack,inventory_rows
w='show-volumes'
start(w,'post-fill-check')
try:
 pack(w)
 rows=inventory_rows(w)
 print([x for x in rows if 'flask' in x.lower()],flush=True)
 print(next(x[:150]for x in state(w).splitlines() if 'inventory pane=' in x))
 cursor=int(re.search(r'inventory pane=\d+ equip=\d+ cursor=(\d+)',state(w)).group(1))
 selectable=[(i,v.strip()) for i,v in enumerate(rows) if v.startswith(' ')]
 origin=next(j for j,(i,v) in enumerate(selectable) if i==cursor)
 for z,target in enumerate(j for j,(i,v) in enumerate(selectable) if 'flask' in v.lower()):
  if target!=origin:n.step(w,f'rep {abs(target-origin)} '+('Down' if target>origin else 'Up')+';wait 0.25')
  print(capturetext(w,'flask-'+str(z))[-550:])
  print(next(l for l in state(w).splitlines() if 'inventory pane=' in l))
  origin=target
 game(w)
 n.archive(w,'seen-water');water('seen-water',0);assert flasks('seen-water')==flasks('post-fill-check')
finally:n.step(w,'quit')
