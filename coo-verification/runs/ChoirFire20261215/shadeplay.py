from walkforage import *
cue='Shade here blocks midday glare.'
def pose(src,verbose=True):
 a=read(r/src);k=a['pid'];p=a['player'];z=(a['metadata']['Turn'],a['cells'][k],a['metadata']['HPSummary'],a['field_ref'](p,'Stacks') if b'ParchedEffect' in p else 0)
 if verbose:print(src,z,flush=True)
 return z
def saved(w,name):
 n.archive(w,name);return pose(name)
def readground(w,d,key,expected,detail=True):
 rows=look(w,d,key)
 assert bool(cue in ' '.join(rows))==expected,(key,rows)
 if detail:
  n.pick(w,rows,'examine');s=capturetext(w,key+'-examine')
  print(key,s[:286],flush=True)
  assert (cue in s)==expected
 game(w)
def cistern(w):
 src='../CoatingWords20261215/rim-walk-arrived'
 start(w,src)
 try:
  t=pose(src);assert t[:2]==(2760,(75,17))
  readground(w,'Period','bare',False)
  readground(w,'Numpad7','west',True);readground(w,'Numpad9','east',True)
  readground(w,'W','note',False)
  assert saved(w,w+'-unchanged')==t
  n.step(w,'tap Numpad9;wait 0.38');watch(w)
  if 'hp=0 ' in state(w):return
  t=saved(w,w+'-east');assert t[1]==(76,16)
  readground(w,'Period','underfoot',True)
 finally:n.step(w,'quit')
def wall(w):
 src='old-wall-leg3'
 start(w,src)
 try:
  t=pose(src)
  readground(w,'W','roll',False,False)
  readground(w,'Numpad9','floor',True)
  assert saved(w,w+'-unchanged')==t
  for j in [20,20,20,4]:
   n.step(w,'rep '+str(j)+' Period;wait 0.24');watch(w)
   if 'hp=0 ' in state(w) or 'input=Normal' not in state(w):return
  t=saved(w,'before-height')
  assert t[:2]==(13490,(60,4)) and t[3]==2
 finally:n.step(w,'quit')
def branch(w,inside):
 src='before-height'
 start(w,src)
 try:
  t=pose(src);assert t[3]==2
  n.step(w,'tap '+('Numpad9' if inside else 'D')+';wait 0.3')
  watch(w)
  readground(w,'Period','stand',inside,False)
  n.step(w,'rep 8 Period;wait 0.23')
  watch(w)
  a=saved(w,w+'-nine');assert a[3]==2 and a[0]==13580
  n.step(w,'tap Period;wait 0.22');watch(w)
  b=saved(w,w+'-ten');assert b[0]==13590 and b[3]==(2 if inside else 3)
  print('final',state(w)[:233],flush=True)
  if not inside:
   n.step(w,'tap F2;wait 0.26')
   print('log',capturetext(w,'deeper')[-470:],flush=True);game(w)
 finally:n.step(w,'quit')
def verify(w,src,shaded):
 start(w,src)
 try:
  before=pose(src)
  readground(w,'Period','resume',shaded)
  assert saved(w,w+'-check')==before
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 for f,args in [(cistern,('cistern',)),(wall,('wall',)),(branch,('in-shade',True)),(branch,('exposed',False)),(verify,('continued','in-shade-ten',True)),(verify,('return-sand','exposed-ten',False))]:
  if f==branch and not (r/'before-height').exists():continue
  if f==verify and not (r/args[1]).exists():continue
  try:f(*args)
  except Exception:traceback.print_exc()
