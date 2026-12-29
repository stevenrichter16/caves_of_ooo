from recovery import *
def check(w,steps,commit=True):
 start(w,src)
 try:
  aim(w)
  for key,label in steps:
   shot(w,key,label)
  if not commit:
   stop(w);n.archive(w,w+'-cancel');assert proof(w+'-cancel')==proof(src);return
  n.step(w,'tap Enter;wait 1.05')
  summarize(w,'after')
  shot(w,'','result')
  if not state(w).startswith('input=Normal\n'):return
  n.archive(w,w+'-paid')
  res=proof(w+'-paid')
  assert res[1]==3620, res[:4]
 finally:n.step(w,'quit')
if __name__=='__main__':
 check('body',[('tap S','south'),('tap D','east')])
 check('floor',[('tap Numpad3;wait 0.20;tap Tab','ground')])
 check('cover',[('tap A','west'),('tap A','beyond'),('tap S','swing'),('tap D','closer')],False)
