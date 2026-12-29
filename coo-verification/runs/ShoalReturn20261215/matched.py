from two import *
def receipt(name):
 a=read(r/name)
 wet=sorted(i for i,bp,b in a['entries'].values() if bp=='SariSnake' and b'WetEffect' in b)
 print('wet snakes',wet,flush=True)
 return wet
def one(w,dx):
 start(w,src)
 try:
  initial=status(src);neighbors(src)
  n.step(w,'wait 1.1')
  capturetext(w,'map')
  cmd='drench sari-snake '+dx+' '
  for cancel in [True,False]:
   pack(w);select(w,'liquid flask');items=itemopts(w);print('rows',items[:6],flush=True)
   assert len([x for x in items if cmd in x])==1
   choose(w,cmd)
   if cancel:
    capturetext(w,'directions');game(w);n.archive(w,w+'-back');assert status(w+'-back')==initial
    assert receipt(w+'-back')==[]
   else:
    n.step(w,'tap Enter;wait 0.48');game(w);log(w);capturetext(w,'applied')
    n.archive(w,w+'-paid');paid=status(w+'-paid')
    assert paid[0]==3610 and paid[3]==[('9873','LiquidFlask',11)]
    wet=receipt(w+'-paid');neighbors(w+'-paid')
    assert wet==['urqu:-1:s'+('0' if dx=='south' else '1')]
 finally:n.step(w,'quit')
 w2=w+'-continued'
 start(w2,w+'-paid')
 try:
  n.step(w2,'wait 0.9');log(w2)
  n.archive(w2,w+'-kept');assert status(w+'-kept')==paid
  assert receipt(w+'-kept')==wet
  pack(w2);select(w2,'liquid flask');print('after',itemopts(w2)[:6],flush=True);capturetext(w2,'result')
 finally:n.step(w2,'quit')
if __name__=='__main__':
 for d in ('south','southeast'):
  try:one(d,d)
  except Exception:
   import traceback;traceback.print_exc()
