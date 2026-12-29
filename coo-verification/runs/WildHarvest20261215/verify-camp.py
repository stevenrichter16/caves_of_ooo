from camp import *
def compare(w,move,section,spending,sites=None,dry=False):
 start(w,bank)
 try:
  if move:n.step(w,move+';wait 0.38')
  n.archive(w,w+'-here');before=items(w+'-here')
  rows=n.cm(w,'Period','menu')
  assert sum('make camp' in s.lower() for s in rows)==1
  text=row(w,rows,'make camp','here')
  if sites:assert sites in text,text
  if dry:assert 'source' in text and 'Set down' in text
  game(w);n.archive(w,w+'-back');assert items(w+'-back')==before
  pack(w);select(w,'settling tray');print(itemopts(w),flush=True)
  choose(w,'make camp');s=capturetext(w,'tray');print(s[-410:],flush=True)
  if sites:assert sites in s,s
  if dry:assert 'source' in s and 'Set down' in s
  if section=='pack':
   n.step(w,'tap Enter;wait 0.32');game(w)
  else:
   game(w);rows=n.cm(w,'Period','again');n.pick(w,rows,'make camp');game(w)
  print([v for v in state(w).splitlines() if v.startswith('log:')][-6:],flush=True)
  capturetext(w,'after');n.archive(w,w+'-placed');after=items(w+'-placed')
  assert after[0]==before[0]+(10 if spending else 0) and len([i for i,b,at in after[2] if at!='carried'])==spending
  if dry:
   assert before==after
   pack(w);select(w,'settling tray');choose(w,'set down south ');n.step(w,'tap Enter;wait 0.35');game(w);n.archive(w,w+'-manual')
   m=items(w+'-manual');assert m[0]==before[0]+10 and any(pos==(50,14) for i,b,pos in m[2])
 finally:n.step(w,'quit')
def reload(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-kept');assert items(w+'-kept')==items(src)
  rows=n.cm(w,'W','menu');print(rows[:16],flush=True);assert 'settling tray' in str(rows);capturetext(w,'kept')
 finally:n.step(w,'quit')
if __name__=='__main__':
 z=sys.argv[1]
 compare(z+'-bank','','world',1,'1 spot')
 compare(z+'-tray','','pack',1,'1 spot')
 assert items(z+'-bank-placed')==items(z+'-tray-placed')
 reload(z+'-continued',z+'-bank-placed')
 compare(z+'-north','tap W','pack',2,'3 spots')
 compare(z+'-dry','rep 4 W','world',0,dry=True)
