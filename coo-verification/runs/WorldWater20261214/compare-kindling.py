from water import *
def outline(name):
 a=read(r/name); f=a['field_ref']; print("Moss",name,[(i,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if bp=='FireMoss' and f(b,'InInventory')==a['pid']],flush=True)
get('free-end');outline('free-end')
for w,c in [('coals-choice','light coals'),('kindle-choice','kindle campfire')]:
 inspect(w,'free-end',c)
 outline(w+'-done')
