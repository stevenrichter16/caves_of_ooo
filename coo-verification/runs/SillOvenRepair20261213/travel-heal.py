from drive import *
import runpy,re
f=runpy.run_path(str(r/'finish-play.py'))
step('travel-with-tonic','quit')
w='eastern-wellmeet';f['launch'](w,'tonic-in-wellmeet')
path=['Numpad3','Numpad3','D','D','Numpad3','D','D','Numpad3','D','D','D','D','Period','Period']+['Period']*15
for k in path:
 s=step(w,'tap '+k)
 hp=int(re.search(r' hp=(\d+)',s).group(1))
 if hp<=34:break
print(s[:650],flush=True)
assert 0<hp<=34
archive(w,'hurt-with-brew')
s=f['open_food'](w,'mending tonic');print(s.split('item menu')[-1][:220],flush=True)
