from attempt import *
import packbed as p
def use(w,item,verb):
 p.pack(w);p.select(w,item);print('OPTIONS',p.itemopts(w),flush=True)
 p.choose(w,verb)
 return step(w,'tap Enter','used',True)
def go(w,mode='vapor'):
 with session(w):
  s,o=step(w,'fog-case '+('vapor' if mode=='leaf' else mode),'base',True)
  if mode=='throw':
   a,b=use(w,'murmurpod','throw')
   print('throw mode',a[:194],flush=True)
   if 'input=ThrowTargeting' in a:
    a,b=step(w,'tap Numpad4','aim',True)
    print('cursor',[l[:210] for l in a.splitlines() if l.startswith(('cursor=','aim='))],flush=True)
    a,b=step(w,'tap Enter;wait .75','hit',True)
    if 'input=Normal' not in a:return
  s,o=step(w,'tap Numpad4','enter',True)
  if mode=='both' or mode=='cover':
   s,o=step(w,'tap Period','remain',True)
  s,o=step(w,'tap L;wait .2','look',True)
  print('read',[l[:284] for l in s.splitlines() if l.startswith(('cursor=','focus='))],flush=True)
  step(w,'tap Escape','back')
  if mode!='throw':n.archive(w,w+'-save')
  step(w,'tap Numpad4','directed',True)
  if mode=='leaf':use(w,'absentmint','apply')
  else:step(w,'rep 4 Numpad4','exit',True)
if __name__=='__main__':go(*sys.argv[1:])
