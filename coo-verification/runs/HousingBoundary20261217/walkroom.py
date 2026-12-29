from room import *
last='../HousingRoom20261217/'
enclosed='Walls enclose this space.'
gapline='Gap in the wall to the northwest.'
doorline='Open doorway to the north.'
def opened(w,s):
 start(w,last+s);do(w,'wait .1');record(w,'first')
def seeLine(w,d,name,expect=None,examine=False,shot=False):
 t=now(w);a=reveal(w,d,name)
 if shot:capture(w,name+'-shot')
 def verdict(rows):
  return [line for line in rows if any(t in line for t in ('Walls enclose','Gap in the wall','Open doorway'))]
 ans=verdict(a)
 print(w,name,now(w),xy(w),ans if ans else a[:3],flush=True)
 if examine:
  n.step(w,'tap X;wait .31')
  b=n.snap(w,name+'-details')
  if shot:capture(w,name+'-inspect')
  print('Examine',verdict(b) or b[:6],flush=True)
  if expect:assert expect in ' '.join(b)
 leave(w);do(w,'wait .1')
 assert now(w)==t
 if expect:assert expect in ' '.join(ans)
 else:assert not ans
def inspect(w,back):
 if not (r/w/'state.txt').exists():opened(w,'finished-'+back)
 seeLine(w,'S','shut',enclosed,True,True)
 move(w,0,-1);turnDoor(w,'W','open','opened')
 move(w,0,0);seeLine(w,'S','open',doorline,True,True)
 move(w,0,-3);seeLine(w,'S','outside',None,True)
 move(w,0,-1);turnDoor(w,'W','close','closed')
 move(w,0,0);seeLine(w,'S','back',enclosed)
 rest(w,'roundtrip-'+w)
def corner(w):
 opened(w,'missing-corner')
 seeLine(w,'W','fromnear',gapline,True,True)
 move(w,0,0);seeLine(w,'S','fromcenter',gapline,True,True)
 move(w,-3,-3);record(w,'out');n.step(w,'scene out')
 move(w,-2,-2);seeLine(w,'D','standing')
 move(w,-1,-1);record(w,'back')
 rest(w,'saved-gap')
