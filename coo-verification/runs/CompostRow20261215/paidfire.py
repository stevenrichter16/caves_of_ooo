from verifyfire import *
from lamp import oil
def record_vials(src):
 a=read(r/src);f=a['field_ref']
 x=sorted((i,bp,f(b,'StackCount') or 1,f(b,'Volume')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid'] and (f(b,'Volume') or bp in ['LampOil','SalvagedTimber','FireMoss','WardOil','PaleSalt','PitchpodResin']))
 print(src,'vials',x,flush=True);return x
def realoil(w,source,term):
 start(w,source)
 try:
  a=feed(w,'W');v=record_vials(source);ini=stock(source)
  lab=row(w,a,term,'landing')
  assert 'lamp oil' in lab and '+15 fuel' in lab and 'Unavailable' not in lab,lab
  game(w);n.archive(w,w+'-back');assert stock(w+'-back')==ini and record_vials(w+'-back')==v
  a=feed(w,'W');row(w,a,term,'apply');n.step(w,'tap Enter;wait 0.25');watch(w);game(w);n.archive(w,w+'-paid');v2=record_vials(w+'-paid');s=stock(w+'-paid');assert s[0]==ini[0]+10
  look(w,'W','loaded');game(w)
 finally:n.step(w,'quit')
def normal(w,src,d,kind='feed',save=False):
 start(w,src)
 try:
  stock(src)
  a=feed(w,d);capture(w,'choice')
  if kind=='wait':game(w);n.step(w,'tap Period;wait 0.29')
  elif kind=='resin':row(w,a,'resin','resin');n.step(w,'tap Enter;wait 0.3')
  else:use(w,a,'timber')
  game(w);watch(w)
  n.archive(w,w+'-done');stock(w+'-done');look(w,d,'returned');capture(w,'result');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 tag=sys.argv[1]
 for f,args in [(realoil,(tag+'-lamp','lamp-before-built','lamp oil')),(realoil,(tag+'-flask','lamp-before-built','3 oil')),(return_to,(tag+'-lampcont',tag+'-lamp-paid','W')),(normal,(tag+'-hot','south-hot','S')),(normal,(tag+'-short','fire-restored-lit','S')),(normal,(tag+'-control','fire-restored-lit','S','wait')),(normal,(tag+'-cooling','t1-wait-ready','S')),(return_to,(tag+'-cont',tag+'-short-done','S'))]:
  try:f(*args)
  except Exception:traceback.print_exc()
