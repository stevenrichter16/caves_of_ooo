from original import *
def show(slot):
 ticks,hp,cell,rows,inv=summary(slot)
 tray=next(o for o in rows if o[0]=='2134')
 stock=next(o for o in rows if o[0]=='2105')
 scale=[(i,n) for i,b,n in inv if b=='VentScale']
 details=ticks,cell,tray[3],tray[-1],tray[4],tray[6],scale,stock[4:6],hp
 print('receipt',slot,details,flush=True)
 return details
def locate(w):
 pack(w)
 n.step(w,'tap End;wait 0.18')
 select(w,'settling tray')
 print('tray',itemopts(w),flush=True)
def use(w,src):
 start(w,src)
 try:
  zero=show(src)
  if src=='full':
   locate(w);print(capturetext(w,'no-room')[-280:]);game(w)
   drop(w,'watering grimoire')
  n.step(w,'rep 3 W;wait 0.35');log(w);assert 'hp=0 ' not in state(w)
  n.archive(w,w+'-walked');old=show(w+'-walked')
  assert old[1]!=(15,13) and old[2:8]==zero[2:8]
  locate(w);choose(w,'gather the vent scale');print(capturetext(w,'gather')[-275:],flush=True);game(w)
  n.archive(w,w+'-back');assert show(w+'-back')==old
  locate(w);choose(w,'gather the vent scale');n.step(w,'tap Enter;wait 0.42')
  game(w);log(w);n.archive(w,w+'-gathered');paid=show(w+'-gathered')
  assert paid[0]==old[0]+10 and paid[2:4]==(0,True) and paid[4:6]==old[4:6] and paid[6]==[('2734',4)] and paid[7]==old[7]
 finally:n.step(w,'quit')
 c=w+'-continued';start(c,w+'-gathered')
 try:
  n.archive(c,c+'-kept');assert show(c+'-kept')==paid
  locate(c);assert not any('gather' in v.lower() for v in itemopts(c));game(c)
  pack(c);n.step(c,'tap End;wait 0.15');select(c,'vent scale');print('use of scale',itemopts(c),flush=True);capturetext(c,'scale')
 finally:n.step(c,'quit')
def compare(w):
 start(w,'room')
 try:
  old=show('room')
  rows=n.cm(w,'S','standing')
  print('standing',rows[:17],flush=True);row(w,rows,'gather the vent scale','gather')
  n.pick(w,rows,'gather the vent scale');game(w);log(w);n.archive(w,w+'-direct');direct=show(w+'-direct')
  assert direct[0]==old[0]+10 and direct[2:4]==(0,False) and direct[6]==[('2734',4)] and direct[7]==old[7]
 finally:n.step(w,'quit')
if __name__=='__main__':use('walk','full')
