from stacklight import *
def one(w,src):
 start(w,src)
 try:
  lights(src);pack(w);select(w,'torch');choose(w,'separate one');n.step(w,'tap Enter;wait 0.4');game(w);n.archive(w,w+'-after');lights(w+'-after')
  rows=look(w,'D','camp')
  if any('ignite >>' in v for v in rows):
   n.pick(w,rows,'ignite >>');print('FIRE',n.snap(w,'ignition')[:33],flush=True)
  game(w);pack(w);select(w,'torch');print('SINGLE',itemopts(w),flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':one('separated',source)
