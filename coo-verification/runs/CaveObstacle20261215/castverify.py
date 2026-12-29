import sys
args=list(sys.argv)
from netbank import *
def fishing(w,how,src):
 start(w,src)
 try:
  before=checksave(src)
  if how=='return':
   assert store(w,'keep')==before
   opts=net(w,'reloaded');assert any('south' in opt and 'unavailable' in opt for opt in opts),opts
   assert any('north' in opt and 'unavailable' not in opt for opt in opts),opts
   n.step(w,'tap Down;wait 0.2');cap=shot(w,'deep');game(w)
   south=point(w,'S','near');assert 'deep' in row(w,south,'cast net','resting').lower();game(w)
   assert store(w,'check')==before
  else:
   opts=net(w,'choices')
   north='cast net north for lake perch';south='cast net south for lake perch'
   assert north in opts and south in opts and len([t for t in opts if 'cast net' in t])==2
   game(w);assert store(w,'cancel')==before
   if how=='pack':
    pack(w);select(w,'knotflax cast net');choose(w,south);shot(w,'southern');n.step(w,'tap Enter;wait 0.4')
   elif how in ['north','south']:
    key='W' if how=='north' else 'S';rows=point(w,key,'where')
    row(w,rows,'cast net','shore')
    n.pick(w,rows,'cast net for lake perch')
   game(w);watch(w);assert 'You land one lake perch.' in state(w)
   after=store(w,'landed')
   assert after[0]==before[0]+10 and after[1]==before[1]
   assert sum(c for i,bp,c in after[3] if bp=='LakePerch')==2
   if how=='north':
    assert len(after[2])==1 and after[2][0][4]==before[0]
   else:
    assert len(after[2])==2 and after[2][0]==before[2][0] and after[2][1][0]==(35,10) and after[2][1][4]==before[0]
   if how=='south':assert after==checksave(args[3])
  print('PASS',w,flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':fishing(args[1],args[2],args[3] if args[2]=='return' else 'before-bank-both')
