from operation import *
src='../BeamSalvage20261215/beam-cut-cancel'
def status(src):
 a=read(r/src);f=a['field_ref'];p=a['pid']; print('TREE',src,a['metadata']['Turn'],a['cells'][p],[(i,bp,a['cells'].get(k),f(b,'HP'),f(b,'StackCount') or 1)for k,(i,bp,b) in a['entries'].items() if i=='4898' and k in a['cells'] or bp in ('Hatchet','SalvagedTimber') and (f(b,'InInventory')==p or a['cells'].get(k)==(29,2))],flush=True)
def branch(w,term):
 start(w,src)
 try:
  status(src);rows=look(w,'D','tree')
  if term!='break':capture(w,'chop')
  if term=='break':
   n.step(w,'tap Down;wait 0.26');info=n.snap(w,'break-row');print('BREAK-ROW',info,flush=True);capture(w,'breaking');game(w)
   n.archive(w,w+'-cancel');status(w+'-cancel');rows=look(w,'D','tree-again')
  n.pick(w,rows,term);watch(w);game(w);n.archive(w,w+'-after');status(w+'-after')
  rows=look(w,'D','after');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 branch('tree-break','break');branch('tree-cut','chop for timber')
