from worktest import *
def inputs(held,bp): return {id for id,(name,count) in held.items() if name==bp}
ready=summary('buy-ready')
paid=summary('buy-paid')
assert summary('checked-paid')==paid
assert summary('bring-paid')==summary('checked-full-after')
assert (paid['player']['drams'],paid['seller']['drams'])==(39,782)
assert (summary('bring-paid')['player']['drams'],summary('bring-paid')['seller']['drams'])==(306,515)
transfers=set()
for b in [P,D,B,'CampBench']:
 transfers|=inputs(ready['seller']['held'],b)
assert len(transfers)==14
assert set(ready['player']['held'])|transfers==set(paid['player']['held'])
assert set(ready['seller']['held'])-transfers==set(paid['seller']['held'])
assert not set(paid['seller']['held'])&set(paid['player']['held'])
bought=inputs(paid['player']['held'],P)
assert len(bought)==15 and '17670' in paid['player']['held']
for case,n,panelTotal,product,bench in [('site-field',15,11,False,None),('interrupted',5,21,False,None),('build-finished',0,26,False,'17670'),('made-tool',0,26,True,'17670'),('checked-tool-done',0,26,True,'17670'),('originalreturn-done',15,11,True,'17600')]:
 a=read(r/case); f=a['field_ref']
 def heldids(bp):return [i for k,(i,t,b) in a['entries'].items() if bp==t and f(b,'InInventory')==a['pid']]
 def located(bp):return [(i,a['cells'][k]) for k,(i,t,b) in a['entries'].items() if bp==t and k in a['cells']]
 on=located(P)
 assert len(on)==panelTotal and len(heldids(P))==n
 assert sorted([i for i,c in on if i in bought]+heldids(P))==sorted(bought)
 if bench:
  assert located('CampBench')==[(bench,(34,14) if bench=='17670' else (45,13))]
  if bench=='17670':
   assert ('17654',(34,11)) in located(D) and ('17656',(33,13)) in located(B)
   assert {c for i,c in on if i in bought}=={(x,y) for x in range(32,37) for y in range(11,16) if x in (32,36) or y in (11,15)}-{(34,11)}
 if product: assert heldids('SteamCondenser')==['17671']
 print(case,a['metadata']['Turn'],len(on),'standing',n,'held',bench,'bench',heldids('SteamCondenser'))
