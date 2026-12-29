import struct
from coals import *
def summarize(src,fireid):
 a=read(r/src);f=a['field_ref'];p=a['pid'];z=result(src)
 fire,=[(i,bp,b) for i,bp,b in a['entries'].values() if i==fireid]
 def num(k):return struct.unpack('<f',struct.pack('<i',f(fire[2],k)))[0]
 burn=b'BurningEffect' in fire[2]
 summary=(z,num('FuelMass'),round(num('Temperature'),3),burn)
 print('PROFILE',src,summary,flush=True)
 return summary
def returntest(w,src,fireid,d,standing):
 start(w,src)
 try:
  z=summarize(src,fireid)
  rows=look(w,d,'continued')
  capture(w,'returned')
  game(w);n.archive(w,w+'-loaded');assert summarize(w+'-loaded',fireid)==z
  n.step(w,'tap Period;wait 0.33');watch(w);game(w);n.archive(w,w+'-waited')
  y=summarize(w+'-waited',fireid);assert y[0][0]==z[0][0]+10 and y[0][3]==standing
  assert y[0][4]==z[0][4]
  look(w,d,'after-wait');game(w)
 finally:n.step(w,'quit')
def trial(w,kind):
 start(w,source)
 try:
  z=summarize(source,'15346');assert z[0][:4]==(3650,'Overworld.2.6.0',(28,2),-18)
  opt='light coals (1 fire-moss)' if kind=='cook' else 'set campfire ablaze'
  def menu(label):
   if kind=='pack':
    pack(w);select(w,'fire-moss');choose(w,'ablaze');s=capturetext(w,label)
   else:
    rows=look(w,'W','hearth');s=row(w,rows,opt,label)
   print('selected',s[-274:],flush=True)
   if kind=='cook':assert 'Rot Choir' not in s and 'cooking' in s
   else:assert '40 standing with the Rot Choir' in s and 'spread' in s and 'light the coals' in s
  menu('preview')
  game(w);n.archive(w,w+'-cancel');assert summarize(w+'-cancel','15346')==z
  menu('confirm')
  n.step(w,'tap Enter;wait 0.44');watch(w);game(w);n.archive(w,w+'-after')
  y=summarize(w+'-after','15346');assert y[0]==(3660,'Overworld.2.6.0',(28,2),-18 if kind=='cook' else -58,[])
  assert y[1]==(19.5 if kind=='cook' else 18.625) and y[3]==(kind!='cook')
  rows=look(w,'W','result');capture(w,'effect');game(w)
 finally:n.step(w,'quit')
def elsewhere(w):
 src='../PackFuel20261215/b-other-spent'
 start(w,src)
 try:
  z=summarize(src,'2738');assert z[0][:4]==(4280,'Overworld.10.11.0',(15,15),0)
  rows=look(w,'D','ground');n.pick(w,rows,'ignite');a=n.snap(w,'sources')
  print('choices',a,flush=True)
  i=next(i for i,x in enumerate(a) if x=='fire-moss' and i+1<len(a) and a[i+1]=='can spread')
  count=sum(len(x)==1 and x.isalpha() for x in a[:i])-1
  if count>0:n.step(w,f'rep {count} Down;wait 0.26')
  s=capturetext(w,'offsite');print('other preview',s[-380:],flush=True)
  assert 'Rot Choir' not in s and 'Fire can spread' in s
  n.step(w,'tap Enter;wait 0.36');watch(w);game(w);n.archive(w,w+'-after');y=summarize(w+'-after','2738')
  assert y[0]==(4290,'Overworld.10.11.0',(15,15),0,[('2151','FireMoss',2)]) and y[3]
 finally:n.step(w,'quit')
if __name__=='__main__':
 import sys,struct
 kind,w=sys.argv[1:3]
 if kind=='continue':returntest(w,sys.argv[3],'15346','W',int(sys.argv[4]))
 elif kind=='other':elsewhere(w)
 else:trial(w,kind)
