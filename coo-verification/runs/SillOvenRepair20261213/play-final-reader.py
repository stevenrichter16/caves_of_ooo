from drive import *
import runpy
f=runpy.run_path(str(r/'finish-play.py'));w='bottle-reader';f['launch'](w,'earned-tonic')
f['open_food'](w,'mending tonic')
cmd(r/'play.py','pick',w,'Examine','wait 0.3;labels keep-or-break')
rows=(r/w/'keep-or-break.labels.txt').read_text();plain=' '.join(rows.split())
assert 'Drink to get an empty tonic flask back.' in plain and 'Throwing breaks the container.' in plain,plain
f['game'](w);archive(w,'examined-brew');step(w,'quit')
w='bottle-reader-drink';f['launch'](w,'safe-with-brew');f['open_food'](w,'mending tonic')
cmd(r/'play.py','pick',w,'drink','wait 0.3');f['game'](w);archive(w,'reader-drink')
s=(r/w/'state.txt').read_text();print(s.split('see:')[0],flush=True)
step(w,'quit')
w='bottle-reader-return';f['launch'](w,'reader-drink');archive(w,'reader-drink-persisted');step(w,'quit')
