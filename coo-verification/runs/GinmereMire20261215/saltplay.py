from baseline import *
def focus(w,origin,query,shot=None):
 pack(w);select(w,origin);rows=itemopts(w)
 print('MENU',origin,rows,flush=True)
 assert sum(query in t.lower() for t in rows)==1
 choose(w,query)
 if shot:capture(w,shot)
def save(w,key):
 game(w);watch(w);n.archive(w,key);return food(key)
def act(w):
 n.step(w,'tap Enter;wait 0.48');watch(w);game(w)
def meal(w,origin,raw=False):
 start(w,'paired')
 try:
  initial=food('paired')
  n.step(w,'tap A;wait 0.42')
  before=save(w,w+'-walk')
  assert before[0][:3]==(8560,'Overworld.3.6.0',(38,10)) and before[1]==initial[1]
  query='eat' if raw else 'salt '
  if not raw:
   focus(w,origin,query,'choice');assert save(w,w+'-cancel')==before
  focus(w,origin,query);act(w);after=save(w,w+'-result')
  assert after[0][0]==8570 and after[0][1:3]==before[0][1:3]
  if raw:
   assert after[1]==[('42025','PaleSalt',1),('71588','LakePerch',1)]
  else:
   assert len(after[1])==1 and after[1][0][1:]==('SaltCuredPerch',1)
   assert after[0][-1]==before[0][-1]
  capture(w,'result')
 finally:n.step(w,'quit')
def carried(w,src):
 start(w,src)
 try:
  assert save(w,w+'-check')==food(src)
  focus(w,'salt-cured perch','eat','packed')
  act(w);eaten=save(w,w+'-eaten')
  assert not eaten[1] and eaten[0][0]==8580 and int(eaten[0][-1].split('/')[0])>6
  capture(w,'after-eat')
 finally:n.step(w,'quit')
def back(w,src):
 start(w,src)
 try: assert save(w,w+'-check')==food(src)
 finally:n.step(w,'quit')
if __name__=='__main__':
 mode,w,*args=sys.argv[1:]
 if mode=='start':meal(w,*args)
 elif mode=='eat':carried(w,*args)
 elif mode=='raw':meal(w,'lake perch',True)
 elif mode=='back':back(w,*args)
 elif mode=='read':inspectmenu(w,*args)
