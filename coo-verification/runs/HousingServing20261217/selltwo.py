from finished import *
from game import show,mark
from worktest import facts
from field import read
key='workroom plan (sketched)'
def atshop(w):
 openat(w,'sketched')
 do(w,'supplysketch')
 move(w,0,1);turnDoor(w,'S','open','leave')
 move(w,0,3);turnDoor(w,'W','close','shut')
 do(w,'tap LeftShift Comma;wait .6;tap A;wait .22;tap Numpad1;wait .35;tap LeftShift Period;wait .8')
 assert 'zone=Overworld.10.10.0' in state(w)
 n.w=w;d=n.seek('9872');print('adjacent',d)
 n.archive(w,w+'-counter');facts(w+'-counter')
 ls=n.chat(w,d,'chat');rows=n.choose(w,ls,'Trade','shop')
 print(rows[68:]);return rows
if __name__=='__main__':atshop('twolots')
