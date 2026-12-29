from vine import *
base='reach-beside'
def attempt(w,mode):
 start(w,base)
 try:
  rows=look(w,'D','menu')
  if mode=='fire':n.pick(w,rows,'kindle vine wall')
  else:
   n.pick(w,rows,'everything here');rows=n.snap(w,'all');print(rows[:25])
   n.pick(w,rows,'vine wall');rows=n.snap(w,'wood');print('real-wall',rows[:25])
   n.pick(w,rows,'break')
  watch(w);game(w);n.archive(w,w+'-after');check(w+'-after')
  if mode=='fire':
   for k in [1,3,6,12]:
    n.step(w,'rep '+str(k)+' Period;wait 0.21');watch(w);game(w);n.archive(w,w+'-wait'+str(k));info=check(w+'-wait'+str(k))
    if not any(i=='10296' for i,*_ in info[1]):break
 finally:n.step(w,'quit')
if __name__=='__main__':attempt(sys.argv[1],sys.argv[2])
