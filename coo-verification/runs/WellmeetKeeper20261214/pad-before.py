from court import *
from helpers import open_food
w='older-pad-menu';start(w,'pads-in-satchel')
open_food(w,'field satchel');n.cmd(r/'play.py','pick',w,'Expand contents');n.step(w,'tap Down;tap Enter;wait 0.15')
rows=readlines(w,'prior-labels');print('prior actions',rows[-10:],flush=True)
assert 'Take to pack' in rows and not any(v.startswith('Apply') for v in rows)
capture(w,'prior-stored-pad');n.step(w,'quit')
