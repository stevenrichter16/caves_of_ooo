from importlib import import_module
from drive import *
v=import_module('verify-host');w='tent-sleep';v.start(w,'under-roof')
step(w,'tap S;wait 0.35');assert 'at=62,19 ' in (r/w/'state.txt').read_text()
step(w,'tap C;tap Period;wait 0.3');rows=snap(w,'bed-underfoot');print(rows[:28],flush=True)
if not any('sleep' in l.lower() for l in rows):
 rows=choose(w,rows,'straw bed','underfoot-options')
choice=next(l for l in rows if 'until the next time' in l);step(w,'tap '+key(rows,choice)+';wait 0.65');print((r/w/'state.txt').read_text()[:800],flush=True)
v.game(w);archive(w,'after-bed');step(w,'quit')
w='return-bed';v.start(w,'after-bed');archive(w,'after-bed-reopened');step(w,'quit')
a=v.read('after-bed');b=v.read('after-bed-reopened');assert a==b;print(a['tick'],a['indoors'],a['host'],a['health'],flush=True)
