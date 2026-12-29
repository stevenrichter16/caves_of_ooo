from actionsquick import *
mark='water for the trail home'
def typekeys(text):return ';'.join('tap '+(c.upper() if c!=' ' else 'Space') for c in text)
with session(sys.argv[1],near) as w:
 a=state(w);pair.pack(w);pair.select(w,'liquid flask');pair.choose(w,'label item')
 act(w,'tap Enter;wait .21;tap Right;tap Down;tap Down;'+typekeys(mark),'typed')
 print('label fields',n.snap(w,'typed-label')[-20:],flush=True)
 k=act(w,'tap Enter;wait .20;tap Enter;wait .21','marked')
 for _ in range(3):
  if mode(k)=='Normal':break
  k=act(w,'tap Escape','leave')
 assert mode(k)=='Normal' and place(a)==place(k)
 m=act(w,'padmod RightShoulder','marked-menu')
 capture(w,'marked-list')
 c=act(w,'pad DpadDown;pad South;wait .24;pad DpadDown;wait .20;pad DpadRight','marked-aim',True)
 assert mark in c.split('aim=')[0] and '11/12 water' in c.split('aim=')[0] and 'B: cancel' in c
 b=act(w,'pad East','marked-return')
 capture(w,'marked-back')
 assert mode(b)=='ControllerMenu' and '11/12 water' in b
 act(w,'pad East','play')
 n.archive(w,w+'-save')
with session(w+'-again',w+'-save') as j:
 z=act(j,'padmod RightShoulder;pad DpadDown;pad South;wait .24;pad DpadDown;wait .20;pad DpadRight','marked-again',True)
 assert mark in z.split('aim=')[0] and '11/12 water' in z.split('aim=')[0]
