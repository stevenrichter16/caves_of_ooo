from cutcheck import *
def cook(w):
 start(w,beside)
 try:
  rows=look(w,'W','again');n.pick(w,rows,'cut up beam');watch(w);game(w)
  n.step(w,'tap F2;wait 0.3');print('log',capturetext(w,'supply')[-442:]);game(w)
  rows=look(w,'W','new-site');n.pick(w,rows,'build unlit campfire');watch(w);game(w)
  before=snap(w,'built');assert before[4][0][2:4]==((28,1),0)
  rows=look(w,'W','camp')
  if any('fuel fire' in s.lower() for s in rows):
   n.pick(w,rows,'fuel fire');rows=menu(w,'choice')
  print('Fuel options',rows,flush=True)
  n.pick(w,rows,'salvaged timber');watch(w)
  rows=menu(w,'fed');game(w);after=snap(w,'paid');check(w+'-paid')
  rows=look(w,'W','how-much');capture(w,'new-hearth')
 finally:n.step(w,'quit')
if __name__=='__main__':cook('beam-fire')
