from field import *
w='journey';a=read(r/'first-arrival');vein=at(a,'TepuiboneVein',(18,4));print('visible vein',vein,flush=True)
d=approach(w,vein);rows=n.cm(w,d,'seam-actions');print(rows,flush=True);capture(w,'vein-menu')
term=next((x for x in rows if any(q in x.lower() for q in ['harvest','chip','pry','mine']) and x not in rows[:1]),None);assert term,rows
n.pick(w,rows,term);log(w)
a=snap_save(w,'harvested');print('earned',mineral(a),flush=True)
