from replay import *
from helpers import open_food
w='pad-wound'
start(w,'traveler-copy')
n.step(w,'stage-pad-fixture;wait 0.1')
ids=(r/w/'fixture-ids').read_text().split()
n.archive(w,'pads-in-satchel')
print('copy setup',ids,flush=True)
open_food(w,'field satchel')
print('expanded',state(w)[:4700],flush=True)
