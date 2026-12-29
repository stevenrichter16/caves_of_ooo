from browse import *
w='food-in-the-chest';start(w,'../ItemFirstStow20261214/peat-chest-continued')
try:
 pack(w);select(w,'wooden chest');n.cmd(r/'play.py','pick',w,'Expand contents');select(w,'dried meat')
 rows=n.snap(w,'stored-food');print(rows[-15:],flush=True);assert 'Take to pack' in rows and all('eat' not in row.lower() for row in rows[-5:])
 capture(w,'food-in-the-chest');n.step(w,'tap Enter;wait 0.23');game(w)
 pack(w);select(w,'dried meat');row=next(x for x in state(w).splitlines() if x.startswith('item menu'));print(row,flush=True);n.cmd(r/'play.py','pick',w,'eat');game(w)
 a=snap_save(w,'unpacked-food-eaten');print('after',a['metadata']['Turn'],[(i,b,a['field_ref'](v,'StackCount') or 1) for i,b,v in a['entries'].values() if i=='2707'],flush=True)
finally:n.step(w,'quit')
