from grounddry import *
def contents(src):
 a=read(r/src);f=a['field_ref'];i=a['pid'];return sorted((o,bp,f(b,'StackCount') or 1,b'WetEffect' in b) for o,bp,b in a['entries'].values() if f(b,'InInventory')==i)
def denied(w,item,src,label,mesh):
 pack(w);select(w,item);opts=itemopts(w);print('menu',w,item,opts,flush=True)
 choose(w,'screen');t=capturetext(w,label);print('read',t[-482:],flush=True)
 assert 'hand sieve' in t.lower() or mesh,t
 assert ('ground' in t.lower())==('rain-' in item),t[-410:]
 n.step(w,'tap Enter;wait 0.25');watch(w);game(w);b=arch(w,'denied');assert b==check(src) and contents(src)==contents(w+'-denied')
def get(w,wet):
 item='rain-loosened' if wet else 'dry clay spoil';start(w,'bank-start')
 try:
  d,key=('A','gather loose') if wet else ('W','harvest')
  rows=n.cm(w,d,'site');row(w,rows,key,'gather');n.pick(w,rows,key);game(w);watch(w);a=arch(w,'taken')
  assert a[0]==3670
  denied(w,item,w+'-taken','packet',False)
 finally:n.step(w,'quit')
def use(w,src):
 start(w,src)
 try:
  a=arch(w,'reloaded');assert a==check(src) and contents(src)==contents(w+'-reloaded')
  pack(w);select(w,'rain-loosened');opts=itemopts(w);print('ready',opts,flush=True)
  assert any('screen and pack both' in v for v in opts)
  t=capturetext(w,'ready');print(t[-385:],flush=True)
  paid(w,'screen and pack both');watch(w);b=arch(w,'sorted')
  assert b[0]==a[0]+10 and sum(count for i,bp,count,loc,wet in b[3] if bp=='FireClay' and loc=='pack')==2
  assert any(bp=='CoarseGrit' and loc=='pack' and count==1 for i,bp,count,loc,wet in b[3])
  assert ('7203','HandSieve',1,'pack',False) in b[3] and not any(i=='17125' for i,*_ in b[3])
 finally:n.step(w,'quit')
def shelf(w,src):
 start(w,src)
 try:
  a=arch(w,'then');assert a==check(src) and contents(src)==contents(w+'-then')
  pack(w);select(w,'fire clay');n.step(w,'tap Escape;wait 0.2');print(capturetext(w,'outcome')[-426:]);game(w)
 finally:n.step(w,'quit')
def real(w,src):
 start(w,src)
 try:
  rows=n.cm(w,'Numpad1','site');n.pick(w,rows,'gather loose');game(w);watch(w);s=arch(w,'taken')
  assert s==check('lighter-gathered')
  denied(w,'rain-loosened',w+'-taken','wet',True)
  pack(w);select(w,'rain-loosened');paidkeys(w,'examine');print('reader',capturetext(w,'detail')[-762:],flush=True);game(w)
  pack(w);select(w,'rain-loosened');paidkeys(w,'drop');game(w);before=arch(w,'ground')
  assert ('17125','RainClaySpoil',1,(58,11),True) in before[3]
  n.step(w,'rep 28 Period;wait 0.45');watch(w);dry=arch(w,'after')
  assert ('17125','RainClaySpoil',1,(58,11),False) in dry[3]
  assert lift(w)==check('ambient-returned')
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 for f,args in [(get,('fresh-wet',True)),(get,('fresh-dry',False)),(real,('fresh-mesh','lighter-light')),(use,('fresh-done','fresh-mesh-returned' if (r/'fresh-mesh-returned').is_dir() else 'ambient-returned')),(shelf,('fresh-saved','fresh-done-sorted'))]:
  try:
   if f==use and (r/'fresh-mesh-returned').is_dir():args=('fresh-done','fresh-mesh-returned')
   f(*args)
  except Exception:traceback.print_exc()
