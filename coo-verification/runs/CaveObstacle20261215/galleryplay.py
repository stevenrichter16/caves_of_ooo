from groundplay import *
def shots(w):
 start(w,original)
 try:
  before=trace(original);opts=inspectpile(w,False);capture(w,'two-flasks');game(w)
  opts=inspectpile(w,True);capture(w,'choices')
  n.pick(w,opts,'Cyan mark')
  rows=n.snap(w,'coat');print('CHOSEN',rows,flush=True)
  assert 'Cyan mark' in rows[0] and '1/12 heat-proofing' in rows[0]
  capture(w,'chosen-coat')
  n.pick(w,rows,'take');watch(w);game(w);n.archive(w,w+'-taken')
  result,b=trace(w+'-taken')
  assert b['2734']==before[1]['2734'] and b['2735']==(None,True,1,True,False)
  rows=look(w,'Period','water');assert '1/12 water' in rows[0] and 'Garden water' in rows[0]
  capture(w,'water-left');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':shots(sys.argv[1])
