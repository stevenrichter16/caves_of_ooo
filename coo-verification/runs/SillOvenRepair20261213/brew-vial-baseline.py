from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'))
w='ink-vial-field-brew'
f['launch'](w,'ink-vial-allotment-arrival')
d=approach(w,'ink-vial-allotment-arrival',64,11,'vial-beside-mature-crop')
step(w,'tap C;tap '+d+';wait 0.3')
rows=snap(w,'harvest-for-vial');step(w,'tap '+key(rows,'harvest into your pack')+';wait 0.3')
f['game'](w);archive(w,'sprigs-and-writing-vial')
s=step(w,'tap I;wait 0.2')
for i in range(7):
 if 'inventory pane=4 ' in s:break
 s=step(w,'tap Tab;wait 0.1')
assert 'inventory pane=4 ' in s
step(w,'tap B;wait 0.3')
st=(r/w/'state.txt').read_text()
print('\n'.join(l[:500] for l in st.splitlines() if 'brew' in l.lower() and not l.startswith('rows:')),flush=True)
step(w,'tap Space;tap Enter;wait 0.35');f['game'](w);archive(w,'writing-vial-tonic')
s=(r/w/'state.txt').read_text(); print(next(l for l in s.splitlines() if l.startswith('pack:')),flush=True)
f['open_food'](w,'mending tonic');cmd(r/'play.py','pick',w,'Examine','wait 0.3;labels impossible-return');f['game'](w)
f['open_food'](w,'mending tonic');cmd(r/'play.py','pick',w,'drink','wait 0.35')
f['game'](w);archive(w,'writing-vial-after-drink')
print('\n'.join(l for l in (r/w/'state.txt').read_text().splitlines() if l.startswith(('log:','zone=')))[:550],flush=True)
step(w,'quit')
