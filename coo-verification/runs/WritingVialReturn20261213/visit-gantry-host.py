from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'))
w='bowl-before';f['launch'](w,'gantry-grain-in-town')
d=approach(w,'gantry-grain-in-town',47,17,'bowl-by-host')
rows=chat(w,d,'host-start')
print(rows,flush=True)
