from compare import *
prev='../ClayScreening20261215/'
def site(w,src,light=False,dry=False):
 start(w,src)
 try:
  before=check(src)
  d,key=('W','harvest') if dry else ('Numpad1','gather loose')
  rows=n.cm(w,d,'open')
  text=row(w,rows,key,'hint')
  assert '3 lb' in text,text
  assert ('wet' in text.lower())!=dry,text
  assert ('Fits' in text)==light and ('Free ' in text)!=light,text
  game(w);t=arch(w,'back');assert t==before and contents(src)==contents(w+'-back')
  rows=n.cm(w,d,'return');n.pick(w,rows,key);game(w);watch(w);capturetext(w,'after')
  b=arch(w,'harvest')
  assert b[0]==before[0]+10
  assert sum(count for _,bp,count,loc,wet in b[3] if bp==('DryClaySpoil' if dry else 'RainClaySpoil') and loc==('pack' if light else (57,12)) and wet!=dry)==1,b
  if not dry:
   opts=n.cm(w,d,'spent');print('spent',opts[:10],flush=True);assert not any(key in v for v in opts);game(w)
 finally:n.step(w,'quit')
def returned(w,src):
 start(w,src)
 try:
  now=arch(w,'reloaded');assert now==check(src) and contents(src)==contents(w+'-reloaded')
  rows=n.cm(w,'Numpad1','wetground');print('site on return',rows[:18],flush=True);capturetext(w,'remaining');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 for f,args in [(site,('loaded',prev+'early-here')),(site,('light',prev+'lighter-light',True)),(site,('dry',prev+'bank-start',True,True)),(returned,('continued','loaded-harvest'))]:
  try:f(*args)
  except Exception:traceback.print_exc()
