from drive import *
import runpy
from shutil import copytree
f=runpy.run_path(str(r/'finish-play.py'))
src=r/'vial-earned-start'
copytree(r.parent/'TineMeasuredInk20261201/tine-copy-continued',src)
w='ink-vial-departure'
f['launch'](w,src.name)
f['open_food'](w,'liquid flask')
cmd(r/'play.py','pick',w,'Drop','wait 0.3')
f['game'](w)
archive(w,'ink-vial-only')
s=step(w,'tap LeftShift Comma;wait 0.65;rep 11 A;tap W;wait 0.2;tap LeftShift Period;wait 1.0')
print(s[:520],flush=True)
archive(w,'ink-vial-allotment-arrival')
step(w,'quit')
