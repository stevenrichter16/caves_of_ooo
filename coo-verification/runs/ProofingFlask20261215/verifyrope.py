from seedrope import *
def snap(src):
 a=read(r/src);f=a['field_ref'];pos=a['cells'][a['pid']];cord=[(i,f(b,'StackCount'))for k,(i,bp,b)in a['entries'].items() if bp=='KnotflaxCord'and f(b,'InInventory')==a['pid']]
 ends=[(i,b'StairsUp'in b or b'StairsDown'in b)for k,(i,bp,b)in a['entries'].items()if bp=='RopeAnchor' and b'RopeShortcut'in b]
 v=(a['metadata']['Turn'],pos,a['metadata']['ActiveZoneID'],sorted(cord),sorted(ends));print(src,v,flush=True);return v
def quick(w,src):
 n.archive(w,src);return snap(src)
def right(w):
 rows=look(w,'D','pin');capture(w,'world');return rows
def inspect(w,src):
 start(w,src)
 try:
  exp=snap(src);rows=right(w);n.pick(w,rows,'everything here');rows=n.snap(w,'layers');n.pick(w,rows,'rope anchor');rows=n.snap(w,'selected');print('anchor',rows[:14]);n.pick(w,rows,'examine')
  print('examine',capturetext(w,'reader')[:642]);game(w)
  pack(w);select(w,'knotflax cord');print('cord',itemopts(w)[:5]);capture(w,'cord');game(w)
  assert quick(w,w+'-back')==exp
 finally:n.step(w,'quit')
def rig(w,bag):
 start(w,'paired-three')
 try:
  snap('paired-three')
  if bag:
   pack(w);print([s for s in inventory_rows(w)if 'cord' in s]);select(w,'knotflax cord');print('options',itemopts(w)[:4]);choose(w,'rig rope');capture(w,'tie');n.step(w,'tap Enter;wait 0.3')
  else:
   rows=right(w);n.pick(w,rows,'rig rope')
  watch(w);game(w);v=quick(w,w+'-tied')
  assert v[0]==9520 and sum(y for x,y in v[3])==1 and len(v[4])==2 and all(y for x,y in v[4])
  if bag:return
  n.step(w,'tap D;wait 0.3');watch(w);rows=look(w,'Period','down');capture(w,'rope-down');n.pick(w,rows,'climb down');n.step(w,'wait 0.7');watch(w);game(w)
  v=quick(w,w+'-below');assert v[1]==(38,14) and v[2]=='Overworld.12.3.2'
 finally:n.step(w,'quit')
def returnup(w,src):
 start(w,src)
 try:
  rows=look(w,'Period','up');capture(w,'rope-up');n.pick(w,rows,'climb up');n.step(w,'wait 0.7');watch(w);game(w);v=quick(w,w+'-back')
  assert v[1]==(51,7) and v[2]=='Overworld.12.3.1' and sum(y for x,y in v[3])==1
  rows=look(w,'Period','back');assert any('climb down' in k for k in rows)
 finally:n.step(w,'quit')
if __name__=='__main__':
 title=sys.argv[1]
 for case in sys.argv[2:]:
  if case=='pack':rig(title+'-pack',True)
  elif case=='ledge':rig(title+'-ledge',False)
  elif case=='up':returnup(title+'-return',title+'-ledge-below')
  else:inspect(title+'-'+case,case)
