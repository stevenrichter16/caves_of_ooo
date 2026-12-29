from actions import *
w='release-oven'
print(cmd(r/'play.py','start',w,'at-oven'),flush=True)
step(w,'wait 0.4;tap C;wait 1.5;tap Q;tap L;wait 0.23;labels learn;tap Escape')
rows=cm(w,'Numpad3','oven')
assert 'Quest step' in rows and 'take a hearthbulb for supper' in rows,rows
pick(w,rows,'take a hearthbulb')
archive(w,'release-bulb')
d=approach(w,'release-bulb',55,23,'release-near-fire')
rows=cm(w,d,'cook-menu')
assert any('cook this stack' in s for s in rows)
pick(w,rows,'cook this stack')
st=step(w,'tap Q;tap L;wait 0.25;labels completed')
assert 'Cooking   ·   Completed' in (r/w/'completed.labels.txt').read_text()
step(w,'tap Escape')
archive(w,'release-done')
step(w,'quit')
import time
time.sleep(1)
w='release-continue'
print(cmd(r/'play.py','start',w,'release-done'),flush=True)
step(w,'wait 0.4;tap C;wait 1.4;tap Q;tap L;wait 0.2;labels continued')
words=(r/w/'continued.labels.txt').read_text()
assert 'Supper at Sill' in words and 'Cooking   ·   Completed' in words
print('Finished Supper via the village oven and campfire, then loaded completion again from disk.',flush=True)
step(w,'tap Down;tap Enter;tap Escape;wait 0.25')
rows=cm(w,d,'rest-contact')
if not any('rest' in s.lower() for s in rows):
    pick(w,rows,'everything here');rows=snap(w,'objects')
    pick(w,rows,'campfire');rows=snap(w,'fire-options')
pick(w,rows,'rest')
result=step(w,'wait 0.3;tap Q;tap L;wait 0.2;labels camp-completed')
assert 'Camp   ·   Completed' in (r/w/'camp-completed.labels.txt').read_text()
print('Completed the camp quest through a real rest.',flush=True)
step(w,'quit')
