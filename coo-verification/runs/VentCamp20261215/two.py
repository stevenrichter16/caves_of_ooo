from catch import *
src='../CatchRain20261215/showers-rain'
def neighbors(src):
 a=read(r/src);x,y=a['cells'][a['pid']]
 for i,(xx,yy),bp in entities(a,'SariSnake'):
  if max(abs(x-xx),abs(y-yy))<4:
   raw=next(b for k,bp,b in a['entries'].values() if k==i)
   print('target',i,(xx,yy),'wet?',b'WetEffect' in raw)
def check(w,term=None):
 start(w,src)
 try:
  print(status(src));neighbors(src)
  capturetext(w,'map')
  pack(w);select(w,'liquid flask');print('pack',itemopts(w)[:10],flush=True);choose(w,term or 'drench sari');capturetext(w,'names')
  if term:
   n.step(w,'tap Enter;wait 0.4');log(w);game(w);n.archive(w,w+'-paid');status(w+'-paid');neighbors(w+'-paid')
  else:game(w);n.archive(w,w+'-back');assert status(w+'-back')==status(src)
 finally:n.step(w,'quit')
if __name__=='__main__':check('before')
