from finished import *
def explain(w,tag,keys=None):
 a=outcome(w,tag,keys)
 print(tag,'totals',a[-33:],flush=True)
 return a
def layout(w):
 openat(w,'ten-viewed')
 assert room.panels(w)==21 and now(w)==5590
 openplan(w)
 a=explain(w,'north')
 assert 'Door north' in a and '10 in place' in a and 'No extra parts needed' in a
 a=explain(w,'east','ledger-click Rotate')
 assert 'Door east' in a and '10 in place' in a
 a=explain(w,'south','tap Enter')
 assert '9 in place' in a and 'Door south' in a and any('wall at the doorway' in i for i in a)
 a=explain(w,'shift','tap Right')
 a=explain(w,'back','tap Left')
 assert '9 in place' in a
 do(w,'ledger-click Back')
 assert any('Try plan here' in i for i in n.snap(w,'out'))
 leave(w)
 assert now(w)==5590 and xy(w)==(34,13)
 move(w,0,1)
 room.lift(w,'S','lift-middle')
 move(w,0,0)
 trace(w)
 openplan(w,tag='lookagain')
 a=explain(w,'recovered','tap Enter;wait .19;tap Enter')
 assert '9 in place' in a and 'No extra parts needed' in a and 'Outside step open' in a
 leave(w)
 rest(w,'south-gap')
def fit(w):
 openat(w,'south-gap')
 assert room.panels(w)==20
 place(w,0,1,0,1,'hinged timber door','newdoor')
 move(w,0,0)
 for x in (0,1):place(w,x,-1,0,-1)
 place(w,1,-1,1,-1)
 for y in (-1,0,1):place(w,1,y,1,0)
 assert room.panels(w)==26
 place(w,0,0,0,-1,'camp bench','table')
 place(w,0,0,1,0,'camp box','supplies')
 move(w,0,1);turnDoor(w,'S','close','shut');move(w,0,0)
 trace(w)
 assert 'door=17654@34,15 closed=True' in held(w)
 assert 'box=17656 at=35,13' in held(w) and 'bench=17600@34,12' in held(w)
 n.step(w,'scene south')
 sky(w,'W','enclosure','Walls enclose')
 rest(w,'south-finished')
def out(w):
 openat(w,'south-finished')
 openplan(w,how='pad')
 a=explain(w,'closed','pad South;wait .17;pad South')
 assert '18 in place' in a and 'Outside step unseen' in a and 'Door south' in a
 do(w,'pad East')
 assert any('Try plan here' in i for i in n.snap(w,'actions'))
 leave(w)
 move(w,0,1);turnDoor(w,'S','open','opened');move(w,0,3);trace(w)
 move(w,0,0)
 openplan(w,how='pad',tag='reenter')
 a=explain(w,'open','pad South;wait .17;pad South')
 assert '18 in place' in a and 'Outside step open' in a and 'Door south' in a
 leave(w)
 move(w,0,1);turnDoor(w,'S','close','shut');move(w,0,0)
 trace(w)
 rest(w,'south-returned')
if __name__=='__main__':
 layout('trysite')
 fit('fit-south')
 out('south-home')
