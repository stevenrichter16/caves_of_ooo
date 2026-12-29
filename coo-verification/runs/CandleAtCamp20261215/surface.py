from seedbaseline import *
def walkpoint(w,dir,src):
 start(w,src)
 try:
  n.step(w,'tap '+dir+';wait 0.28');watch(w);game(w);n.archive(w,w+'-spot');inspect(w+'-spot')
 finally:n.step(w,'quit')
def blanket(w):
 start(w,'seed-blanket-after')
 try:
  inspect('seed-blanket-after');rows=look(w,'Period','planted')
  n.pick(w,rows,'bedroll underfoot')
  print('Reach',capturetext(w,'bed')[:401])
  game(w);n.archive(w,w+'-seen');inspect(w+'-seen')
 finally:n.step(w,'quit')
if __name__=='__main__':
 walkpoint('overfire','A','between-between')
 if checkpoint('overfire-spot')[2]==(17,19):tryit('seed-fire','overfire-spot',False)
 blanket('see-bed')
