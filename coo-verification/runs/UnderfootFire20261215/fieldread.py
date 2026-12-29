from tally import *
shelf='../SharedFlame20261215/tally-cache-stored'
near='../SharedFlame20261215/near-at-tally'
loose='../SharedFlame20261215/in-sack-near'
title='A wet-stained tally, folded small'
def doc(src,where='2064',known=0,tick=None):
 a=read(r/src);f=a['field_ref'];p=a['pid'];es=a['entries']
 k,b=next((k,b) for k,(i,bp,b)in es.items() if i=='2071' and bp=='WaysiteNoteDrover3')
 it=f(b,'InInventory');owner=es[it][0] if it else a['cells'].get(k)
 nread=a['raw'].count(b'document_read.waysite-drover-3')
 s=(a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][p],owner,nread,f(a['player'],'Drams'),[(i,bp,f(b,'StackCount') or 1)for i,bp,b in es.values()if it and it!=p and f(b,'InInventory')==it])
 print('STATE',src,s,flush=True)
 assert owner==(es[p][0] if where=='pack' else where) and nread==known and (tick==None or s[0]==tick)
 return s
def go(w,steps):
 n.step(w,steps+';wait 0.28')
def contents(w):
 rows=look(w,'A','here');n.pick(w,rows,'open');go(w,'rep 2 Down')
def show(w,key,label):
 go(w,key);t=capturetext(w,label);print('TEXT',label,t[:246],flush=True);return t
def readthere(w,src=shelf,pad=False):
 start(w,src)
 try:
  before=doc(src,known=int(pad),tick=4360)
  contents(w);t=capturetext(w,'ready');print('READY',t[:364],flush=True);assert 'Read' in t and 'Take all' in t
  if not pad:
   t=show(w,'tap F1','info');assert 'Read it' in t and title not in t
   game(w);n.archive(w,w+'-unread');assert doc(w+'-unread')==before
   contents(w)
  t=show(w,'pad West' if pad else 'tap Digit1','page');assert title in t and 'Eleven at the hedge' in t
  t=show(w,'tap Escape','returned');assert 'Read' in t and 'drover' in t and 'input=PickupOpen' in state(w)
  game(w);n.archive(w,w+'-after');after=doc(w+'-after',known=1)
  assert before[:4]+before[5:]==after[:4]+after[5:]
 finally:n.step(w,'quit')
def take(w,src):
 start(w,src)
 try:
  contents(w);go(w,'tap Enter');watch(w);game(w);n.archive(w,w+'-after');doc(w+'-after','pack',0,4370)
 finally:n.step(w,'quit')
def tobox(w):
 start(w,loose)
 try:
  doc(loose,'pack',0,4360);n.walk(w,loose,41,9,w+'-near');watch(w);doc(w+'-near','pack')
  a=look(w,'A','box');game(w);pack(w);select(w,"drover's tally");print('CHOICES',itemopts(w),flush=True)
  choose(w,'put in');go(w,'tap Enter');watch(w);game(w);n.archive(w,w+'-stored');doc(w+'-stored','2731')
  a=look(w,'A','box-again')
  if any('manage fitting' in t for t in a):
   n.pick(w,a,'manage fitting');a=n.snap(w,'fitting');print('FITTING',a[:17],flush=True)
  if any('take up' in t for t in a):
   n.pick(w,a,'take up');watch(w);game(w);n.archive(w,w+'-picked');doc(w+'-picked','2731')
  else:game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 readthere('sack');readthere('again','sack-after',True);take('take',shelf);tobox('walk')
