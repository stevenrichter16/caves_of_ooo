import runpy
from browse import *
sipmod=runpy.run_path(str(r/'compare-flasks.py'));sip=sipmod['sip'];saved=sipmod['saved']
w='last-sip';start(w,'drink-at-wellmeet-continued')
try:
 for j in range(3):sip(w,'tonic flask')
 a=saved(snap_save(w,'empty-glass'), '14837'); print('emptied:',a,flush=True);assert a[1:]==[0,'',0,True]
 pack(w);select(w,'tonic flask');m=next(x for x in state(w).splitlines() if x.startswith('item menu'));print(m,flush=True);assert 'drink water' not in m.lower();game(w)
finally:n.step(w,'quit')
start(w+'-continue','empty-glass')
try:
 assert saved(snap_save(w+'-continue','empty-glass-continued'),'14837')==a
 d=approach(w+'-continue','12480');rows=n.cm(w+'-continue',d,'refill-empty');line=next(x for x in rows if '4 water into flask' in x.lower());capture(w+'-continue','refill-original-glass')
 n.pick(w+'-continue',rows,line);game(w+'-continue');v=saved(snap_save(w+'-continue','refilled'),'14837');print('refilled same glass',v,flush=True);assert v==[a[0]+10,4,'water',0,True]
finally:n.step(w+'-continue','quit')
