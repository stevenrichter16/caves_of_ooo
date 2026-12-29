from groundcheck import *
prev='../ProofingFlask20261215/'
original=prev+'loose-two'
def trace(s):
 a=check(s);return checkpoint(s),a
def inspectpile(w,c):
 if c:
  rows=look(w,'Period','at-feet')
  n.pick(w,rows,'everything here')
 else:n.step(w,'tap G;wait 0.24')
 rows=n.snap(w,'everything' if c else 'pickup')
 print('OPTIONS',rows,flush=True)
 for word,amount in [('Cyan mark','1/12 heat-proofing'),('Garden water','1/12 water')]:
  assert len([q for q in rows if word in q and amount in q])==1
 return rows
def take(w,c=False):
 start(w,original)
 try:
  before=trace(original);opts=inspectpile(w,c);game(w)
  n.archive(w,w+'-cancel');assert before==trace(w+'-cancel')
  opts=inspectpile(w,c)
  n.pick(w,opts,'Cyan mark')
  if c:
   opts=n.snap(w,'coat');print('CHOSEN',opts,flush=True)
   assert 'Cyan mark' in opts[0] and '1/12 heat-proofing' in opts[0]
   n.pick(w,opts,'take')
  watch(w);game(w);n.archive(w,w+'-taken');result,b=trace(w+'-taken')
  assert b['2734']==before[1]['2734'] and b['2735']==(None,True,1,True,False)
  rows=look(w,'Period','left');assert '1/12 water' in rows[0] and 'Garden water' in rows[0]
  game(w)
 finally:n.step(w,'quit')
def resume(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-back');assert trace(src)==trace(w+'-back')
  rows=look(w,'Period','left');assert 'Garden water' in rows[0] and '1/12 water' in rows[0]
  game(w);n.step(w,'tap G;wait 0.35');watch(w);game(w);n.archive(w,w+'-both')
  z,b=trace(w+'-both');assert b['2734']==(None,True,1,False,True) and b['2735']==(None,True,1,True,False)
  prior=contents(prev+'bottle-caught');assert contents(w+'-both')[1:]==prior[1:]
 finally:n.step(w,'quit')
if __name__=='__main__':
 w=sys.argv[1];mode=sys.argv[2]
 if mode=='resume':resume(w,sys.argv[3])
 else:take(w,mode=='c')
