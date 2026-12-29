from drive import *
import json,runpy
f=runpy.run_path(str(r/'finish-play.py'))
w='rebrew'
s=step(w,'tap I;wait 0.2')
for i in range(8):
 if 'inventory pane=4 ' in s:break
 s=step(w,'tap Tab;wait 0.12')
assert 'inventory pane=4 ' in s
step(w,'tap B;wait 0.3;tap Down;tap Space;wait 0.2')
s=(r/w/'state.txt').read_text()
print('\n'.join(l for l in s.splitlines() if l.startswith('log:'))[-650:],flush=True)
step(w,'tap Enter;wait 0.35')
f['game'](w);archive(w,'rebottled-ink-vial')
def read(name):return json.loads(cmd(r/'read-vial.py',r/name))
state=read('rebottled-ink-vial')
goods=state['pack'];print({i:x for i,x in goods.items() if x['blueprint'] in ('BrewedTonic','WritingInkVial','SeamleafSprig','SeamleafSeed')},flush=True)
assert sum(x['blueprint']=='BrewedTonic' and x['writingVial'] and x['mending'] and i!='17123' for i,x in goods.items())==1 and not any(x['blueprint'] in ('WritingInkVial','SeamleafSprig') for x in goods.values())
step(w,'quit')
w='second-continue';f['launch'](w,'rebottled-ink-vial');archive(w,'rebottled-continued');assert read('rebottled-continued')==state
step(w,'quit')
