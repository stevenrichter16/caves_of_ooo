from browse import *
import runpy
st=runpy.run_path(str(r/'compare-flasks.py'))['saved']
w=sys.argv[1] if len(sys.argv)>1 else 'read-draw-at-the-well'
src='drink-at-wellmeet-continued'
start(w,src)
try:
 a=st(read(r/src),'14837');d=approach(w,'12480');rows=n.cm(w,d,'well-actions');print(a,rows,flush=True)
 line=next(x for x in rows if x.lower() in ('draw water','drink here','drink water here','drink from the well','drink from this source'))
 capture(w,'two-water-actions');n.pick(w,rows,line);game(w);b=st(snap_save(w,w+'-after'),'14837');print('after',b,state(w).splitlines()[3:8],flush=True)
 assert b==[a[0],3,'water',0,True],(a,b)
finally:n.step(w,'quit')
