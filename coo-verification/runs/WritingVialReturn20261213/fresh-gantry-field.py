from drive import *
import runpy,shutil
f=runpy.run_path(str(r/'finish-play.py'))
w='fresh-gantry-field';src='unvisited-gantry-origin'
shutil.copytree(r.parent/'SillOvenRepair20261213/seamleaf-start',r/src)
f['launch'](w,src)
s=step(w,'tap LeftShift Comma;wait 0.6;rep 5 D;tap S;tap LeftShift Period;wait 1')
print(s.splitlines()[:2],flush=True);assert 'Overworld.7.7.0' in s
archive(w,'unvisited-gantry-field');step(w,'quit')
