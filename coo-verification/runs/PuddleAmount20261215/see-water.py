from cisplay import *
from browse import pack,inventory_rows
w='show-flask'
start(w,'post-fill-check')
try:
 pack(w)
 rows=inventory_rows(w)
 print([x for x in rows if 'flask' in x.lower()],flush=True)
 print(next(x[:150]for x in state(w).splitlines() if 'inventory pane=' in x))
 cursor=int(re.search(r'inventory pane=\d+ equip=\d+ cursor=(\d+)',state(w)).group(1))
 selectable=[(i,v.strip()) for i,v in enumerate(rows) if v.startswith(' ')]
 origin=next(j for j,(i,v) in enumerate(selectable) if i==cursor)
 target=next(j for j,(i,v) in enumerate(selectable) if 'flask' in v.lower() and ('water' in v.lower() or '3/12' in v))
 if target!=origin:n.step(w,f'rep {abs(target-origin)} '+('Down' if target>origin else 'Up')+';wait 0.25')
 print(capturetext(w,'three-water')[-540:])
 game(w)
 n.archive(w,'seen-water');water('seen-water',0);assert flasks('seen-water')==flasks('post-fill-check')
finally:n.step(w,'quit')
