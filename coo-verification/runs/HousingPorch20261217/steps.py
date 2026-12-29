from hut import *
import room
room.X,room.Y=34,13
def trace(w):
 print('step', now(w),xy(w),room.panels(w),[s[:95] for s in re.findall(r'((?:door|bench|box)=.*?)(?= door=| panel=| box=| hp=| rock=|$)',held(w))],flush=True)
def openat(w,src):
 start(w,src);do(w,'wait .1');trace(w)
def remaining(w):
 side(w,1)
 assert room.panels(w)==26
 room.finish(w)
 place(w,0,0,-1,0,'camp box','box-west')
 move(w,0,-1)
 turnDoor(w,'W','close','shut')
 move(w,0,0)
 trace(w)
 assert 'door=17654@34,11 closed=True' in held(w) and 'box=17656 at=33,13' in held(w)
 n.step(w,'scene proof-finished')
 sky(w,'S','enclosure','Walls enclose',True)
 rest(w,w+'-finished')
def courtyard(w):
 move(w,0,-1);turnDoor(w,'W','open','out')
 move(w,0,-3);trace(w);move(w,0,0);trace(w)
def oldstock(w):
 move(w,0,-1);turnDoor(w,'W','open','leave')
 move(w,0,-3);trace(w)
 do(w,'rep 14 D;rep 3 S')
 trace(w)
 assert xy(w)==(48,13)
 turnDoor(w,'A','open','enter-old')
 do(w,'rep 2 A')
 trace(w)
 assert xy(w)==(46,13)
 a=reveal(w,'Numpad1','stock')
 print(a[:24],flush=True)
 send(w,a,'open')
 print(n.snap(w,'tostore')[:47])
def homestock(w):
 do(w,'tap B;wait .2;tap Escape;wait .23;rep 2 D')
 trace(w);assert xy(w)==(48,13)
 turnDoor(w,'A','close','old-shut')
 do(w,'rep 3 W;rep 14 A')
 trace(w);assert xy(w)==(34,10)
 n.step(w,'scene doorstep')
 move(w,0,-1);turnDoor(w,'W','close','new-shut');move(w,0,0)
 trace(w)
 assert '17601-IronSpikeComponent' in held(w) and 'FireClay' in held(w)
 a=reveal(w,'A','newstock')
 send(w,a,'open');do(w,'tap Right')
 print(n.snap(w,'put')[:56])
