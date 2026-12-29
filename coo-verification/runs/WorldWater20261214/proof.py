from verify import *
w='proof-fire'
start(w,'free-end')
try:
 rows=n.cm(w,'D','choices');print('init',rows,flush=True)
 assert 'light coals (1 fire-moss)' in rows and any('ablaze' in line and 'spread' in line for line in rows)
 for i in range(9):
  if 'nearby plants' in ' '.join(rows):break
  n.step(w,'tap Down;wait 0.09');rows=n.snap(w,'selected')
 assert 'nearby plants' in ' '.join(rows),rows
 capture(w,'warning')
 n.step(w,'tap Enter;wait 0.4');log(w);game(w);n.archive(w,'proof-fire-started')
 assert any(t[1]=='FieldCampfire' and t[5] for t in get('proof-fire-started')[2])
 rows=n.cm(w,'D','response');print('response',rows,flush=True)
 assert not any('cool campfire' in line for line in rows)
 if any('put out fire >>' in l for l in rows):
  n.pick(w,rows,'put out fire');rows=n.snap(w,'choose');print('payment',rows,flush=True)
  n.pick(w,rows,'liquid flask')
 else:n.pick(w,rows,'douse campfire')
 log(w);game(w);n.archive(w,'proof-fire-doused')
 t=get('proof-fire-doused')
 assert any(e[1]=='FieldCampfire' and not e[5] and e[3]<150 for e in t[2])
 assert any(e[1]=='LiquidFlask' and e[2]==11 for e in t[2])
 rows=n.cm(w,'D','doused');print('result',rows,flush=True)
 assert 'Flame remaining: 0' in ' '.join(rows)
 capture(w,'out')
finally:n.step(w,'quit')
inspect('proof-coals','free-end','light coals')
assert get('proof-coals-done')==get('field-ignited')
field('proof-direct','proof-coals-done')
loaded('proof-continue','proof-direct-done')
