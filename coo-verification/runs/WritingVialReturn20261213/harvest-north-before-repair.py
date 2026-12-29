from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'))
w='torn-grain-harvest';f['launch'](w,'unvisited-gantry-field')
source='unvisited-gantry-field'
for i,x in enumerate([4,3],1):
 loc='torn-beside-row-'+str(i);d=approach(w,source,x,3,loc)
 step(w,'tap C;tap '+d+';wait 0.3');rows=snap(w,'finite-row-'+str(i));print(rows[:15],flush=True)
 act=key(rows,'harvest');step(w,'tap '+act+';wait 0.3');f['game'](w)
 source='torn-gantry-grain-'+str(i);archive(w,source)
 print(next(l for l in (r/w/'state.txt').read_text().splitlines() if l.startswith('pack:')),flush=True)
st=step(w,'tap LeftShift Comma;wait 0.6;tap S;tap LeftShift Period;wait 1')
print(st.splitlines()[:2],flush=True);assert 'Overworld.7.8.0' in st
archive(w,'torn-grain-in-town');step(w,'quit')
