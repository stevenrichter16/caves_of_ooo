from browse import *
w='prior-sill-read';start(w,'paper-given')
try:
 pack(w);select(w,'lantern oil recipe');n.cmd(r/'play.py','pick',w,'read (1 new recipe)');print(state(w).splitlines()[:8],flush=True);game(w)
 a=snap_save(w,'sill-pack-known');print(a['metadata']['Turn'],a['cells'][a['pid']],[(x[0],x[1]) for x in a['entries'].values() if x[1]=='LanternOilRecipe' and a['field_ref'](x[2],'InInventory')==a['pid']],b'make_ward_oil' in a['player'],flush=True)
finally:n.step(w,'quit')
