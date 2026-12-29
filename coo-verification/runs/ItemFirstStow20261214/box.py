from browse import *
from outfit import close
w='collect-camp-box';src='../CraftStorageAndRecipeBook20261130/chest-taken'
start(w,src)
try:
 d=approach(w,'15194');q=n.cm(w,d,'at-box');print(q,flush=True)
 if 'manage box >>' in q:
  n.pick(w,q,'manage box');q=n.snap(w,'manage');print('manage',q,flush=True)
 row=next(t for t in q if 'take up' in t.lower());n.pick(w,q,row);game(w);n.archive(w,'two-held-boxes')
 a=read(r/'two-held-boxes');f=a['field_ref'];boxes=[(i,bp) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid'] and bp in ['BaseChest','CampBox']];print(a['metadata']['Turn'],boxes,flush=True);assert len(boxes)==2
finally:n.step(w,'quit')
