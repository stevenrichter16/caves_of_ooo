from nest import *
def check(w,dir,tag,spent):
 menu,reading=inspect(w,dir,tag)
 for text in [menu,reading]:
  clean=' '.join(text.split())
  assert ('already disturbed' if spent else 'may rouse') in clean,clean
  assert ('may rouse' if spent else 'already disturbed') not in clean
  assert not any(x in clean for x in ('brows watch','A foot in that hollow','safe','16 defenders'))
def test(w,mode,prefix):
 src={'walk':'first-by','around':'first-by','return':prefix+'-walk-over','legacy':'first-over'}[mode]
 expected=info(src)
 start(w,src)
 try:
  status(w)
  if mode=='around':
   n.step(w,'tap Numpad9;wait 0.25');status(w)
   x=keep(w,'skirted');assert x[1]==2680 and x[3]==(54,18) and x[4:]==expected[4:]
   check(w,'S','unchanged',False)
   n.step(w,'tap Numpad3;wait 0.25');status(w)
   y=keep(w,'past');assert y[3]==(55,19) and y[4:]==x[4:]
  elif mode=='walk':
   check(w,'D','intact',False)
   assert keep(w,'back')==expected
   n.step(w,'tap D;wait 0.40');status(w)
   live=keep(w,'over');assert live[1]==2680 and live[3]==(54,19) and live[4][2]==1 and len(live[5])==16
   check(w,'Period','spent',True);assert keep(w,'seen')==live
  else:
   check(w,'Period','remembered',True);assert keep(w,'loaded')==expected
   if mode=='return':
    n.step(w,'tap A;wait 0.4');status(w)
    a=keep(w,'west');assert a[3]==(53,19) and a[4]==expected[4]
    n.step(w,'tap D;wait 0.4');status(w)
    b=keep(w,'restep');assert b[3]==(54,19) and b[4]==expected[4] and set(b[5])<=set(expected[5])
    check(w,'Period','stepped-again',True);assert keep(w,'final')==b
  print('PASS',w,flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':test(*args[1:4])
