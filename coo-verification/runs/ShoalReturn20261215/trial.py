from air import *
import struct
def obs(path):
 a=read(r/path);f=a['field_ref'];pid=a['pid']
 def q(b,key):
  v=f(b,key);return round(struct.unpack('<f',struct.pack('<i',v))[0],5) if v is not None else None
 torch='5af19e50c1904d1bae18f0978a67e61a'
 b=next(b for i,bp,b in a['entries'].values() if i==torch and bp=='Torch')
 k,c=next((k,b) for k,(i,bp,b) in a['entries'].items() if i=='28406' and bp=='CampAwning')
 d=(a['metadata']['Turn'],q(b,'Moisture'),q(b,'FuelMass'),f(b,'InInventory')==pid,a['cells'][pid],a['cells'][k],f(c,'PlacementSerial'),a['metadata']['HPSummary'],a['metadata']['ActiveZoneID'])
 print('receipt',path,d,flush=True);return d
def bypack(w,name,prior,after,back=False):
 pack(w);select(w,'torch');print('items',itemopts(w),flush=True)
 choose(w,'air out');hint=capturetext(w,name);print('offer',hint[-349:],flush=True);assert 'awning west' in hint and str(prior)+'% to '+str(after)+'%' in hint
 if not back:n.step(w,'tap Enter;wait 0.4')
 game(w)
def trial(tag='proof'):
 w=tag+'-pack';start(w,shelter)
 try:
  initial=obs(shelter)
  bypack(w,'first',72,57,True);n.archive(w,tag+'-cancel');assert obs(tag+'-cancel')==initial
  bypack(w,'dry',72,57);log(w);n.archive(w,tag+'-one');paid=obs(tag+'-one');assert paid[:2]==(7440,.57) and paid[2:]==initial[2:]
 finally:n.step(w,'quit')
 w=tag+'-cloth';start(w,shelter)
 try:
  rows=n.cm(w,'A','surface');print('cloth',rows[:14],flush=True);assert len([x for x in rows if 'air out' in x])==1
  n.step(w,'tap Down;wait 0.18');print(capturetext(w,'choice')[-370:]);n.step(w,'tap Enter;wait 0.34');game(w);log(w);n.archive(w,tag+'-world');assert obs(tag+'-world')==paid
 finally:n.step(w,'quit')
 w=tag+'-again';start(w,tag+'-one')
 try:
  n.archive(w,tag+'-kept');assert obs(tag+'-kept')==paid
  bypack(w,'fifty-seven',57,42);bypack(w,'forty-two',42,27)
  n.archive(w,tag+'-three');three=obs(tag+'-three');assert three[:2]==(7460,.27) and three[2:]==initial[2:]
  n.step(w,'tap D;wait 0.26');print('moved',state(w)[:141],flush=True);pack(w);select(w,'torch');print('away',itemopts(w),flush=True);assert not any('air out' in s.lower() for s in itemopts(w));game(w)
 finally:n.step(w,'quit')
 w=tag+'-reload';start(w,tag+'-three')
 try:
  n.archive(w,tag+'-final');assert obs(tag+'-final')==three
  pack(w);select(w,'torch');choose(w,'examine');n.step(w,'tap Enter;wait 0.3');print('examined',capturetext(w,'torch')[:405])
 finally:n.step(w,'quit')
if __name__=='__main__':trial()
