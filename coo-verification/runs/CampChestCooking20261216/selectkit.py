from replay import *
def pack(w):
 s=n.step(w,'tap I;wait 0.20')
 if 'inventory pane=0 ' in s:s=n.step(w,'tap Tab;wait 0.20')
 assert 'inventory pane=1 ' in s
def inventory_rows(w):
 return next(l.split(': ',1)[1].split(' | ') for l in state(w).splitlines() if l.startswith('rows:'))
def select(w,needle):
 rows=inventory_rows(w);cursor=int(re.search(r'inventory pane=\d+ equip=\d+ cursor=(\d+)',state(w)).group(1))
 selectable=[(i,v.strip()) for i,v in enumerate(rows) if v.startswith(' ')]
 origin=next(j for j,(i,v) in enumerate(selectable) if i==cursor)
 target=next(j for j,(i,v) in enumerate(selectable) if v.lower().startswith(needle))
 if target!=origin:n.step(w,f'rep {abs(target-origin)} '+('Down' if target>origin else 'Up'))
 n.step(w,'tap Enter;wait 0.22')
