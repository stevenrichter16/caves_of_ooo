import runpy
from drive import *
from shutil import copyfile
f=runpy.run_path(str(r/'finish-play.py'))
who='seamleaf-gather'
f['launch'](who,'seamleaf-start')
d=approach(who,'seamleaf-start',64,11,'at-seamleaf')
step(who,'tap C;tap '+d+';wait 0.3')
rows=snap(who,'ripe-sprig');print(rows,flush=True)
step(who,'tap '+key(rows,'harvest into your pack')+';wait 0.3');f['game'](who)
archive(who,'loose-sprig')
print((r/who/'state.txt').read_text().split('pack:')[1].splitlines()[0],flush=True)
step(who,'tap LeftShift Comma;wait 0.6;tap D;tap LeftShift Period;wait 1')
archive(who,'sprig-arrival')
print((r/who/'state.txt').read_text().splitlines()[:6],flush=True)
step(who,'quit')
