from importlib import import_module
from drive import *
v=import_module('verify-host'); w='new-arrival';v.start(w,'before-job');d=follow(w,'11575','walked-to-host');rows=chat(w,d,'initial-options');print(rows,flush=True)
offer=next(x for x in rows if 'wrong' in x.lower() or 'could use a hand' in x.lower() or ('cloth' in x.lower() and '[' in x and '?' in x))
rows=choose(w,rows,offer,'concern-pitch');print(rows,flush=True)
assert 'people I name as guests' in ' '.join(rows) and any('cloak' in x for x in rows)
v.game(w);step(w,'quit')
