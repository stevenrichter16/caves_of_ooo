from catch import *
def arch(w,s):
 name=w+'-'+s
 n.archive(w,name);return status(name)
def use(w,term,shot=None):
 pack(w);select(w,'liquid flask' if 'vial' not in w else 'writing ink vial')
 print('offered', [x for x in itemopts(w) if term in x or 'catch' in x],flush=True)
 choose(w,term)
 if shot:print(capturetext(w,shot)[-370:],flush=True)
 n.step(w,'tap Enter;wait 0.42');log(w);game(w)
def branch(w,through):
 src='before-one';start(w,src)
 try:
  old=status(src)
  for cancel in [True,False]:
   if through:
    pack(w);select(w,'liquid flask');print('pack',itemopts(w)[:8],flush=True)
    choose(w,'catch 1 water')
    if cancel:print(capturetext(w,'pack-row')[-370:])
    else:n.step(w,'tap Enter;wait 0.42')
   else:
    rows=n.cm(w,'Numpad9','frame'+str(cancel));print(rows[:18],flush=True)
    if cancel:capturetext(w,'frame-row')
    else:n.pick(w,rows,'catch 1 water')
   game(w);log(w)
   if cancel:assert arch(w,'back')==old
  v=arch(w,'paid');assert v[0]==2340 and v[3]==[('9873','LiquidFlask',12)] and v[-2:]==(3,1)
  rows=n.cm(w,'Numpad9','full');print(rows[:18],flush=True);game(w)
  return v
 finally:n.step(w,'quit')
def cross(w,src):
 start(w,src)
 try:
  assert arch(w,'kept')==status(src);use(w,'pour water here');arch(w,'empty')
  d=approach(w,'7199');print('second',d);arch(w,'arrive')
  rows=n.cm(w,d,'second');print(rows[:18],flush=True);capturetext(w,'second-row')
  n.pick(w,rows,'catch 2 water');game(w);log(w);a=arch(w,'spent')
  assert a[3]==[('9873','LiquidFlask',2)] and a[-2:]==(3,3)
  rows=n.cm(w,d,'drained');print(rows[:18],flush=True);game(w)
 finally:n.step(w,'quit')
def kept(w,src):
 start(w,src)
 try:
  s=arch(w,'kept');assert s==status(src)
  if s[0]<2400:n.step(w,'rep '+str((2400-s[0])//10)+' Period;wait 0.32')
  rows=n.cm(w,'Numpad9','after');print(rows[:18],flush=True);game(w)
  pack(w);select(w,'writing ink vial' if 'vial' in w else 'liquid flask');print(itemopts(w)[:6]);assert not any('catch ' in t for t in itemopts(w))
  game(w);arch(w,'after')
 finally:n.step(w,'quit')
def ink(w,src):
 start(w,src)
 try:
  status(src);use(w,'catch 3 water','vial-row');v=arch(w,'paid')
  assert v[0]==19210 and v[3]==[('17124','WritingInkVial',3)] and v[-1]==3
  rows=n.cm(w,'Numpad9','drained');print(rows[:18]);game(w);capturetext(w,'caught')
 finally:n.step(w,'quit')
def run(f,*args):
 try:return f(*args)
 except Exception:
  import traceback;traceback.print_exc()
if __name__=='__main__':
 p=run(branch,'west-pack',True);f=run(branch,'west-frame',False);print('equal?',p is not None and p==f,flush=True)
 if p:
  run(cross,'east','west-pack-paid')
  if (r/'east-spent').exists():run(kept,'fresh','east-spent')
 run(ink,'vial-morning','vial-wet')
 if (r/'vial-morning-paid').exists():run(kept,'vial-again','vial-morning-paid')
