from drive import *
import runpy,shutil
f=runpy.run_path(str(r/'finish-play.py'))
if __name__=='__main__':
 w='gantry-bowl-scout';src='gantry-exchange-origin'
 shutil.copytree(r.parent/'GantryCaravanStock20261128/archives/Exchange2150',r/src)
 f['launch'](w,src)
 s=step(w,'tap LeftShift Comma;wait 0.6;tap W;tap LeftShift Period;wait 0.9')
 print(s.splitlines()[:2],flush=True);assert 'Overworld.7.7.0' in s
 archive(w,'gantry-northern-field')
 step(w,'quit')
