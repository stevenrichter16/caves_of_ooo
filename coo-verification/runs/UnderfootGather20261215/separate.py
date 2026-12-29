from stacklight import *
def undo(w,src):
 start(w,src)
 try:
  lights(src);pack(w);select(w,'torch');opts=itemopts(w);print('TOOLS',opts,flush=True)
  choose(w,'drop');n.step(w,'tap Enter;wait 0.31');notes=n.snap(w,'amount');print('DROP',notes[-14:],flush=True)
  if any('1 of 2' in s for s in notes)or any('1 / 2' in s for s in notes):n.step(w,'tap Enter;wait 0.36')
  game(w);watch(w);n.archive(w,w+'-after');lights(w+'-after')
  rows=look(w,'D','east')
  if any('ignite >>' in v for v in rows):
   n.pick(w,rows,'ignite >>');print('FIRE',n.snap(w,'ignition')[:23],flush=True)
  game(w);pack(w);select(w,'torch');print('ALONE',itemopts(w),flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':undo('split',source)
