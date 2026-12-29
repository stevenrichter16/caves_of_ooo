from steps import *
def east(w):
 openat(w,"ten-with-plan")
 assert room.panels(w)==21 and '17653-WorkroomPlan' in held(w)
 # The back and left sides are already present. Continue the front across
 # the former doorway, leaving a gap in the right side instead.
 for x in (0,1):place(w,x,-1,0,-1)
 place(w,1,-1,1,-1)
 place(w,1,-1,1,0)
 place(w,1,1,1,0)
 place(w,1,0,1,0,'hinged timber door','entrance')
 move(w,0,0)
 place(w,0,0,-1,0,'camp bench','working')
 place(w,0,0,0,-1,'camp box','goods')
 move(w,1,0);turnDoor(w,'D','close','shut');move(w,0,0)
 trace(w)
 assert room.panels(w)==26 and 'door=17654@36,13 closed=True' in held(w)
 assert 'box=17656 at=34,12' in held(w) and 'bench=17600@33,13' in held(w)
 sky(w,'A','enclosed','Walls enclose')
 n.step(w,'scene east')
 rest(w,'east-complete')
def back(w):
 openat(w,'east-complete');move(w,1,0);turnDoor(w,'D','open','front')
 move(w,3,0);trace(w);move(w,0,0);trace(w)
 sky(w,'W','entered','Open doorway to the east')
 move(w,1,0);turnDoor(w,'D','close','closed');move(w,0,0)
 sky(w,'W','inside','Walls enclose')
 rest(w,'east-again')
if __name__=='__main__':
 east('eastwork')
 back('eastreturn')
