from settle import *
w='held';travel(w,-1,0);a=snap_save(w,'back-at-counter');print('stock on return',[(i,b) for _,(i,b,t) in a['entries'].items() if b in ('WardedCloak','Panacea') and a['field_ref'](t,'InInventory')==next(k for k,(i,b,t) in a['entries'].items() if b=='SaccharineEnvoy' and k in a['cells'])],flush=True)
claim(w)
