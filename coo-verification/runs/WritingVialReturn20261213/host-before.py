from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'));w='bowl-before'
f['game'](w)
d=follow(w,'15233','beside-gantry-host');rows=chat(w,d,'original-host-menu')
print(rows,flush=True)
