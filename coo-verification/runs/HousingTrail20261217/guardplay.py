from hut import *
def reverse(w,src,rot):
 start(w,src+'-halfway')
 after(w,'wait .15','returning')
 assert panels(w)==8 and held(w).count('panel=')==7
 for d in order[7:]:fit(w,rot,*d)
 fit(w,rot,0,-1,'hinged timber door','door')
 move(w,*turn(0,0,rot))
 turnDoor(w,bearing(0,-1,rot),'close','closed')
 assert 'closed=True' in held(w)
 place(w,*turn(0,0,rot),*[(1,1),(-1,1)][rot],'camp box','boxfirst')
 assert 'box=17597' in held(w)
 if not rot:
  do(w,'pantry full')
  print('LIMIT',held(w)[:54],flush=True)
 place(w,*turn(0,0,rot),*[(1,0),(0,1)][rot],'shade awning','awning')
 assert panels(w)==4 and held(w).count('panel=')==11
 assert 'overhead=True' in held(w) and 'holds=17598-LakePerchx2' in held(w)
 sky(w,bearing(1,1,rot),'interior','Walls enclose',not rot)
 rest(w,w+'-hut')
def use(w,src,rot):
 start(w,src+'-hut')
 after(w,'wait .16','load')
 assert panels(w)==4 and held(w).count('panel=')==11 and 'overhead=True' in held(w)
 key=bearing(0,-1,rot)
 turnDoor(w,key,'open','out')
 move(w,*turn(0,-2,rot))
 after(w,'wait .2','path')
 move(w,*turn(0,0,rot))
 turnDoor(w,key,'close','home')
 assert 'closed=True' in held(w)
 a=reveal(w,bearing(1,1,rot),'stock')
 send(w,a,'open');ls=n.snap(w,'box')
 print('stock',ls[:13],flush=True)
 assert 'lake perch' in ls and 'Take one [1]' in ls
 t=now(w)
 after(w,'tap Digit1','food',rot==1)
 assert now(w)==t+10 and 'holds=17598-LakePerchx1' in held(w)
 assert 'LakePerchx1' in held(w).split(' box=')[0] and 'overhead=True' in held(w)
 sky(w,bearing(1,1,rot),'shelter','Walls enclose')
 rest(w,w+'-food')
def heldstock(w,src):
 start(w,src+'-food');after(w,'wait .13','last')
 assert 'LakePerchx1' in held(w).split(' box=')[0] and 'holds=17598-LakePerchx1' in held(w)
 assert 'closed=True' in held(w) and 'overhead=True' in held(w) and held(w).count('panel=')==11
 closebuild(w)
if __name__=='__main__':
 for w,src,rot in [('northfinal','clean',0),('eastfinal','east',1)]:
  reverse(w,src,rot);sleep(.85)
  use(w+'back',w,rot);sleep(.85)
  heldstock(w+'last',w+'back')
