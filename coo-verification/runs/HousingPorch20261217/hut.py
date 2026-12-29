from travel import *
def turn(x,y,rot):
 for i in range(rot): x,y=1-y,x
 return x,y
def bearing(x,y,rot):
 for i in range(rot): x,y=-y,x
 return D[x,y]
def fit(w,rot,x,y,piece='timber wall panel',tag=None):
 u,v=turn(x,y,rot)
 a=max(0,min(1,u));b=max(0,min(1,v))
 place(w,a,b,u-a,v-b,piece,tag)
order=[(-1,2),(0,2),(1,2),(2,2),(-1,1),(-1,0),(-1,-1),(2,1),(2,0),(2,-1),(1,-1)]
def hut(w,rot):
 start(w,'../HousingRoom20261217/arrival-wood')
 after(w,'awning','before')
 assert 'CampAwningx1' in held(w)
 assert xy(w)==(45,13) and panels(w)==15
 for i,d in enumerate(order):
  fit(w,rot,*d)
  if i==6:n.archive(w,w+'-halfway')
 fit(w,rot,0,-1,'hinged timber door','door')
 assert 'closed=False' in held(w)
 finishhut(w,rot)
def finishhut(w,rot):
 move(w,*turn(0,0,rot))
 turnDoor(w,bearing(0,-1,rot),'close','closed')
 assert 'closed=True' in held(w)
 place(w,*turn(0,0,rot),*[(1,0),(0,1)][rot],'shade awning','cloth')
 place(w,*turn(0,0,rot),*[(1,1),(-1,1)][rot],'camp box','box')
 assert panels(w)==4 and held(w).count('panel=')==11
 assert 'overhead=True' in held(w)
 sky(w,bearing(1,1,rot),'interior','Walls enclose',True)
 rest(w,w+'-hut')
def revisit(w,src,rot):
 start(w,src+'-hut')
 after(w,'wait .2','again')
 assert 'overhead=True' in held(w) and panels(w)==4 and held(w).count('panel=')==11
 sky(w,bearing(1,1,rot),'stowed','Walls enclose')
 a=reveal(w,bearing(1,1,rot),'openbox')
 send(w,a,'open');ls=n.snap(w,'stock')
 print('contents',ls[:17],flush=True)
 assert 'perch' in ' '.join(ls)
 leave(w)
 key=bearing(0,-1,rot)
 turnDoor(w,key,'open','outside')
 move(w,*turn(0,-2,rot))
 after(w,'wait .2','path')
 move(w,*turn(0,0,rot))
 turnDoor(w,key,'close','home')
 assert 'closed=True' in held(w)
 after(w,'wait .25','done',True)
 closebuild(w)
