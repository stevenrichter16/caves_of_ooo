from inspectwater import *
src='../BeatingFloor20261215/cistern-east'
def flasks(archive):
 a=read(r/archive);f=a['field_ref']
 x=sorted((i,f(b,'Volume'),f(b,'Capacity'),b'water' in b) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid'] and bp=='LiquidFlask')
 print('flasks',archive,x,flush=True)
 return x
def water(archive,stock):
 assert cisstate(archive)==[('15068',stock,(75,15))]
def menu(w,tag,k,screen=False):
 rows=look(w,'Numpad7',tag)
 if screen:capture(w,tag+'-picture')
 label='No water left.' if k==0 else 'Water remaining: '+str(k)+' '+('unit.' if k==1 else 'units.')
 t=' '.join(rows)
 assert label in t,(tag,t[:280])
 assert ('drink water here' in t)==(k>0)
 assert ('into flask' in t)==(k>0)
 return rows
def detail(w,rows,tag,stock):
 n.pick(w,rows,'examine');s=capturetext(w,tag);print('examine',s[:386],flush=True)
 assert ('No water left.' if not stock else 'Water remaining: '+str(stock)+' units.') in s
 assert 'the water is dark' not in s
 game(w)
def drinks(w):
 start(w,src)
 try:
  water(src,3);initial=flasks(src);detail(w,menu(w,'first',3,True),'reader',3)
  for k in (3,2,1):
   rows=menu(w,'drink-'+str(k),k,k==1)
   n.pick(w,rows,'drink water here');watch(w);game(w)
   save=w+'-left-'+str(k-1)
   n.archive(w,save);water(save,k-1)
   assert pose(save,False)==pose(src,False) and flasks(save)==initial
  detail(w,menu(w,'empty',0),'empty-examine',0)
 finally:n.step(w,'quit')
def fill(w):
 start(w,src)
 try:
  rows=menu(w,'first',3)
  n.pick(w,rows,'draw 3 water into flask');watch(w);game(w)
  save=w+'-bottled'
  n.archive(w,save);water(save,0)
  assert flasks(save)==[('10242',12,12,False),('9873',3,12,True)]
  detail(w,menu(w,'drained',0),'drained-examine',0)
 finally:n.step(w,'quit')
def back(w,old):
 start(w,old)
 try:
  detail(w,menu(w,'return',0,True),'dry-reader',0)
  save=w+'-check'
  n.archive(w,save);water(save,0)
  assert pose(save,False)==pose(old,False) and flasks(save)==flasks(old)
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 for fn,args in [(drinks,('drinking',)),(fill,('filling',)),(back,('post-drink','drinking-left-0')),(back,('post-fill','filling-bottled')),(back,('old-empty','../BeatingFloor20261215/before-water-2'))]:
  try:fn(*args);print('OK',args,flush=True)
  except Exception:traceback.print_exc()
