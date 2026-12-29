from browse import *
w='get-a-drink-at-wellmeet'; start(w,'../VillageOvenHarvest20261213/roasted-reloaded')
try:
 print('before',state(w).splitlines()[:4],flush=True)
 pack(w);select(w,'healing tonic');m=next(x for x in state(w).splitlines() if x.startswith('item menu'));print(m,flush=True)
 use=next(x for x in m.split(': ',1)[1].split(' | ') if x.lower().startswith(('drink','apply','use')))
 n.cmd(r/'play.py','pick',w,use);game(w)
 s=snap_save(w,'after-tonic');print('after tonic',state(w).splitlines()[:6],flush=True)
 d=approach(w,'12480');rows=n.cm(w,d,'well-menu');print('well',rows,flush=True)
 if any('everything here' in x.lower() for x in rows) and not any('flask' in x.lower() for x in rows):
  n.pick(w,rows,'everything here');rows=n.snap(w,'what-is-here');print(rows,flush=True)
 print('next menu',rows,flush=True)
 if not any('flask' in x.lower() for x in rows):
  game(w);pack(w);select(w,'tonic glass');m=next(x for x in state(w).splitlines() if x.startswith('item menu'));print(m,flush=True)
  opts=m.split(': ',1)[1].split(' | ');use=next(x for x in opts if 'water' in x.lower() and any(y in x.lower() for y in ['fill','draw']));n.cmd(r/'play.py','pick',w,use)
 else:
  n.pick(w,rows,next(x for x in rows if 'flask' in x.lower()))
 game(w);a=snap_save(w,'wellmeet-water');print('after fill',state(w).splitlines()[:4],[(i,b,a['field_ref'](raw,'Volume')) for i,b,raw in a['entries'].values() if b=='TonicFlask' and a['field_ref'](raw,'InInventory')==a['pid']],flush=True)
finally:n.step(w,'quit')
