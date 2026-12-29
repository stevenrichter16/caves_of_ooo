from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'))
who='seamleaf-market'
f['launch'](who,'sprig-arrival')
d=approach(who,'sprig-arrival',47,20,'near-inn-counter')
print('direction',d,flush=True)
rows=chat(who,d,'sella');print(rows[:40],flush=True)
rows=choose(who,rows,'Trade','sella-prices');print(rows[:90],flush=True)
