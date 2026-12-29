from fire import *
def status(src):
 o=obs(src)
 a=read(r/src); f=a['field_ref']
 def q(b,key):
  v=f(b,key);return round(struct.unpack('<f',struct.pack('<i',v))[0],4) if v is not None else None
 fs=[(i,bp,q(b,'FuelMass'),q(b,'Temperature')) for k,(i,bp,b) in a['entries'].items() if a['cells'].get(k)==(34,11) and bp in ['Campfire','FieldCampfire','CampHearth','SpreadCookingCoals']]
 print('fire',fs,flush=True);assert fs
 return (o,fs)
def test(w,bag):
 start(w,near)
 try:
  pack(w);select(w,'torch');print('distant',itemopts(w));assert not any('dry by' in x for x in itemopts(w));game(w)
  n.step(w,'tap A;wait 0.3');n.archive(w,w+'-before');before=status(w+'-before')
  if bag:
   pack(w);select(w,'torch');print('items',itemopts(w));choose(w,'dry by');print('dry',capturetext(w,'choice')[-411:]);game(w)
   n.archive(w,w+'-back');assert status(w+'-back')==before
   pack(w);select(w,'torch');choose(w,'dry by');n.step(w,'tap Enter;wait 0.27')
  else:
   rows=n.cm(w,'A','fire');print('world',rows[:16],flush=True)
   n.step(w,'rep 2 Down;wait 0.2');print('choice',capturetext(w,'choice')[:328])
   n.pick(w,rows,'dry torch')
  print('paid',state(w)[:405],flush=True);game(w);n.archive(w,w+'-paid');res=status(w+'-paid')
  assert res[0][0]==before[0][0]+10 and res[0][3] and res[0][2]==before[0][2]
 finally:n.step(w,'quit')
 name=w+'-fresh';start(name,w+'-paid')
 try:
  n.archive(name,w+'-kept');assert status(w+'-kept')==res;inspect(name)
 finally:n.step(name,'quit')
 return res
if __name__=='__main__':
 import sys
 m=sys.argv[1]
 x=test(m+'-bag',True);y=test(m+'-cell',False);print('matched',x==y,x,y);assert x==y
