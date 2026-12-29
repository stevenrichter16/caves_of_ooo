from oils import *
def bench(src):
 a=read(r/src);pid=a['pid'];f=a['field_ref'];stuff=[(i,bp,f(b,'StackCount') or 1,b'MaterialProcessInput' in b,b'make_ward_oil' in b)for k,(i,bp,b)in a['entries'].items() if f(b,'InInventory')==pid and bp in ('FrogOil','LampOil','LanternOil','Torch')]
 print(src,pose(src,False),stuff,flush=True);return (pose(src,False),stuff)
def ready(w):
 start(w,'earned')
 try:
  bench('earned')
  n.walk(w,'earned',60,3,w+'-aisle');n.walk(w,w+'-aisle',59,6,w+'-bench');bench(w+'-bench')
  rows=look(w,'W','menu');capture(w,'choose')
  n.pick(w,rows,'strain 2');watch(w);game(w);n.archive(w,w+'-paid');bench(w+'-paid')
  n.step(w,'tap F2;wait 0.24');print(capturetext(w,'record')[-370:],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':ready(sys.argv[1])
