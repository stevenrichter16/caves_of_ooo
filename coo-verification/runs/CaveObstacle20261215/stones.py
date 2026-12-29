from mire import *
def visit(w):
 src='../NestReturn20261215/first-by'
 start(w,src)
 try:
  trace(w)
  for x,y,direction,tag in [(44,17,'A','spire'),(44,21,'S','wall'),(33,3,'Numpad7','cache')]:
   n.walk(w,src,x,y,w+'-'+tag)
   a=info(w+'-'+tag)
   trace(w)
   view(w,direction,tag)
   assert keep(w,tag+'-read')==a
   src=w+'-'+tag+'-read'
   if tag=='spire':
    n.step(w,'tap A;wait 0.3')
    trace(w)
    v=keep(w,'bumped');src=w+'-bumped'
    print('after bump',a[:4],v[:4],flush=True)
  print('PASS',w)
 finally:n.step(w,'quit')
visit(args[1])
