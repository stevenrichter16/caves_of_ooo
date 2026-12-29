from operation import *
def go(w,src):
 start(w,src)
 try:
  d=approach(w,'17563');watch(w);print('BEARING',d,flush=True);n.archive(w,w+'-near')
  rows=look(w,d,'post');capture(w,'post');n.pick(w,rows,'examine');info=n.snap(w,'examine');print('READER',info[:24],flush=True)
  game(w);n.archive(w,w+'-looked');watch(w)
  n.step(w,'tap A;tap A;wait 0.4');watch(w);n.archive(w,w+'-past')
  for phase in ('near','looked','past'):
   a=read(r/(w+'-'+phase));print('FIELD',phase,a['metadata']['Turn'],a['cells'][a['pid']],at(a,'HitchingPost',(20,16)),at(a,'DroversTrough',(21,16)),flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':go('road-post','../DeviceGround20261215/draw-pack-after')
