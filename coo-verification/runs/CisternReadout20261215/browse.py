from replay import *
from helpers import game
def pack(w):
 s=n.step(w,'tap I;wait 0.20')
 if 'inventory pane=0 ' in s:s=n.step(w,'tap Tab;wait 0.20')
 assert 'inventory pane=1 ' in s
def inventory_rows(w):
 return next(l.split(': ',1)[1].split(' | ') for l in state(w).splitlines() if l.startswith('rows:'))
def choose_category(w,category):
 categories=[l for l in inventory_rows(w) if not l.startswith(' ')]
 n.step(w,'tap F3;wait 0.15')
 rows=n.snap(w,'category-list');print('category labels',rows[-23:],flush=True)
 index=categories.index(category)+1
 n.step(w,f'rep {index} Down;tap Enter;wait 0.15')
def select(w,needle):
 rows=inventory_rows(w);cursor=int(re.search(r'inventory pane=\d+ equip=\d+ cursor=(\d+)',state(w)).group(1))
 selectable=[(i,v.strip()) for i,v in enumerate(rows) if v.startswith(' ')]
 origin=next(j for j,(i,v) in enumerate(selectable) if i==cursor)
 target=next(j for j,(i,v) in enumerate(selectable) if v.lower().startswith(needle))
 if target!=origin:n.step(w,f'rep {abs(target-origin)} '+('Down' if target>origin else 'Up'))
 n.step(w,'tap Enter;wait 0.22')
def cp_image(w,label):
 capture(w,label)
def initial():
 w='prior-category';start(w,'../WellmeetKeeper20261214/pad-final-reloaded');pack(w);rows=inventory_rows(w)
 assert 'field satchel' in ' '.join(rows[rows.index('Miscellaneous'):])
 choose_category(w,'Containers');rows=inventory_rows(w);print('before',rows,flush=True)
 assert not any('satchel' in l for l in rows) and any('waterskin' in l for l in rows)
 cp_image(w,'only-liquid-holders');n.step(w,'quit')
if __name__=='__main__':initial()
