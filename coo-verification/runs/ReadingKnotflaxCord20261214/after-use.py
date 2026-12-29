from browse import *
def known(src):
 a=read(r/src);f=a['field_ref']
 return {'tick':a['metadata']['Turn'],'pack':[(i,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if bp=='KnotflaxCord' and f(b,'InInventory')==a['pid']],'snares':[(i,list(a['cells'][k])) for k,(i,bp,b) in a['entries'].items() if bp=='KnotflaxSnare' and k in a['cells']]}
w='lay-a-snare';src='after-inspected';start(w,src)
try:
 pack(w);select(w,'knotflax cord');q=n.snap(w,'cord-actions');print('snare choices',q,flush=True)
 opts=[x for x in q if x.lower().startswith('lay cord snare ')]
 if opts:n.cmd(r/'play.py','pick',w,opts[0].lower())
 else:
  results=[x.strip().lower() for x in state(w).splitlines() if x.startswith('item menu ')]
  assert results, q
  choices=[x.strip() for x in results[0].split(': ',1)[1].split(' | ') if x.strip().startswith('lay')]
  assert choices,results;n.cmd(r/'play.py','pick',w,choices[0]);qq=n.snap(w,'lay-choices');print(qq,flush=True)
  if any(x.lower().startswith('lay cord snare ') for x in qq):n.cmd(r/'play.py','pick',w,next(x.lower() for x in qq if x.lower().startswith('lay cord snare ')))
 game(w);n.archive(w,'snare-laid');before=known(src);after=known('snare-laid');print(before,after,flush=True)
 assert before['pack']==[('9282',2)] and after['pack']==[('9282',1)] and len(after['snares'])==len(before['snares'])+1
finally:n.step(w,'quit')
w='return-to-snare';start(w,'snare-laid')
try:
 n.archive(w,'snare-continued');assert known('snare-laid')==known('snare-continued')
finally:n.step(w,'quit')
