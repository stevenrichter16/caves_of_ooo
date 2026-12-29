from cutcheck import *
def approach(w,src):
 start(w,src)
 try:
  check(src);n.walk(w,src,20,3,w+'-beside');watch(w)
  base=sample(w+'-beside');assert base[1:3]==('Overworld.2.6.0',(20,3))
  for d,t in [('Period','underfoot'),('A','sprig'),('D','pockets')]:
   rows=look(w,d,t)
   if any(x=='examine' for x in rows):
    n.pick(w,rows,'examine');print(capturetext(w,t+'-read')[:510],flush=True)
   game(w)
  stable=save(w,'cancel')
  assert stable[:2]==(base[0],(20,3))
  rows=look(w,'D','action');print('rows',rows[:21],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':approach('pocket-check',beside)
