from store import *
w='make-room';start(w,'space-for-one')
try:
 pack(w);select(w,'fire clay');n.cmd(r/'play.py','pick',w,'Drop');game(w)
 n.step(w,'tap G;wait .18');q=n.snap(w,'room');print(q,flush=True);n.pick(w,q,'dried meat');game(w);n.archive(w,'both-taken')
 a=read(r/'both-taken');f=a['field_ref'];items=[(i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid']]
 print(items,flush=True);assert ('2707','DriedMeat',2) in items
finally:n.step(w,'quit')
