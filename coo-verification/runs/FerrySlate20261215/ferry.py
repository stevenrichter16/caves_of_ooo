from dryfuel import *
land='../PeatWater20261215/bank-draw'
note,post,basket='10323','10319','10320'
def visit(w,src=land):
 start(w,src)
 try:
  for name,item in [('slate',note),('post',post),('basket',basket)]:
   d=approach(w,item);print('at',name,d,state(w).splitlines()[0][:158],flush=True)
   menu=look(w,d,name);capture(w,name+'-menu')
   if name=='slate':
    if any('read' in s.lower() for s in menu):
     n.pick(w,menu,'read');print('document',capturetext(w,'words')[:720],flush=True)
    game(w);n.archive(w,w+'-arrived');pose(w+'-arrived')
   elif name=='post':
    n.pick(w,menu,'examine');print('examine',capturetext(w,'post-read')[:620],flush=True);game(w)
    n.step(w,'tap Period;wait 0.23');watch(w)
   else:
    if any('open' in s.lower() for s in menu):n.pick(w,menu,'open');print('inside',capturetext(w,'contents')[:580],flush=True)
    game(w);n.archive(w,w+'-there');pose(w+'-there')
 finally:n.step(w,'quit')
if __name__=='__main__':visit(sys.argv[1])
