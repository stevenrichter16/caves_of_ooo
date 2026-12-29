from grove import *
def beside(w,src):
 start(w,src)
 try:
  a=details(src);assert a[0:2]==(3710,(20,3))
  n.walk(w,src,42,19,w+'-beside');watch(w)
  a=read(r/(w+'-beside'));p=a['pid']
  assert a['cells'][p]==(42,19)
  for k,(i,bp,b) in a['entries'].items():
   if i=='7132':print('basket',i,bp,a['cells'][k],re.findall(rb'[A-Za-z][A-Za-z0-9_.]+Part',b))
  rows=look(w,'Numpad3','first');capture(w,'the-basket')
  n.pick(w,rows,'examine');print('examine',capturetext(w,'basket-words')[:650]);game(w)
  pack(w);select(w,'mendleaf sprig');print('sprig',itemopts(w));game(w)
  rows=look(w,'Numpad3','open');n.pick(w,rows,'open');print('storage',capturetext(w,'inside')[:635]);game(w)
  save(w,'checked')
 finally:n.step(w,'quit')
if __name__=='__main__':
 import re
 beside('basket-check','result-reloaded')
