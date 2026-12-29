from passage import *
import craft
room.X,room.Y=34,13
base='../HousingSketch20261217/sketched'
def log(w,keys='wait .05'):
 do(w,keys+';wait .14;bedlog')
 print((r/w/'rolls.txt').read_text().splitlines()[-1],flush=True)
def peek(w,label,cmd=''):
 if cmd:do(w,cmd)
 rows=n.snap(w,label)
 print(rows[:22],flush=True)
 return rows
def kit(w):
 openat(w,base)
 log(w,'rollkit')
 craft.finding(w,'cord')
 n.cmd(r/'play.py','pick',w,'Craft with')
 a=craft.read(w,'weaving')
 print(a[:a.index('SELECTED RECIPE')][-24:])
def sleepfrom(w,src,out):
 openat(w,src);log(w)
 a=reveal(w,"Period","proof-underfoot");print(a[:24],flush=True)
 assert "hand it over" not in " ".join(a)
 send(w,a,"sleep until");log(w)
 assert now(w)==6000
 n.step(w,"scene proof-dawn");rest(w,out)
def beginout(w,src):
 openat(w,src)
 if xy(w)==(33,14):
  room.lift(w,'Period','recovered');log(w)
 room.move(w,0,1);turnDoor(w,'S','open','out');log(w,'rep 3 S')
 assert xy(w)==(34,17)
 room.place(w,0,4,1,0,'woven bedroll','yard')
 log(w);n.step(w,'scene proof-yard');rest(w,'yard-laid')
def manage(w,d,name):
 a=reveal(w,d,name)
 send(w,a,'manage fitting')
 b=n.snap(w,name+'-manage')
 print(b[:18],flush=True);return b
