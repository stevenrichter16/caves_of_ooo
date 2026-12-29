from dryfuel import *
def see(w,base,x,y,side,key):
 start(w,base)
 try:
  n.walk(w,base,x,y,w+'-near');watch(w)
  rows=look(w,side,'next');capture(w,'adjacent');game(w)
  n.step(w,'tap '+side+';wait 0.27');watch(w);game(w);n.archive(w,w+'-on')
  assert pose(w+'-on',False)[1]==(x+1,y)
  rows=look(w,'Period','here');capture(w,'underfoot')
  if any('examine' in k for k in rows):
   n.pick(w,rows,'examine');print('details',capturetext(w,'details')[:429])
  game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':see('cave-stone','../CoatTopUpPreview20261201/first-worn-coat',39,12,'D','down')
