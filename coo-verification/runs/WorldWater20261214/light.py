from water import *
w='field-lit'
start(w,'free-end')
try:
 rows=n.cm(w,'D','start');n.pick(w,rows,'light coals (1 fire-moss)');game(w);n.archive(w,'field-ignited');get('field-ignited')
 rows=n.cm(w,'D','flame');print(rows,flush=True);n.pick(w,rows,'pour');capture(w,'before');print(n.snap(w,'preview'),flush=True)
 n.step(w,'tap Enter;wait 0.48');game(w);n.archive(w,'field-prior');get('field-prior')
 rows=n.cm(w,'D','after');print(rows,flush=True);capture(w,'prior-puddle')
finally:n.step(w,'quit')
