from devices import *
src='../WorldWater20261214/post-portable-done'
def inventory(src):
 a=read(r/src); f=a['field_ref'];print('WATER',src, a['metadata']['Turn'],a['metadata']['ActiveZoneID'],a['cells'][a['pid']],[(i,bp,f(b,'Stock'),f(b,'Volume')) for k,(i,bp,b) in a['entries'].items() if (i in ('17564','9873') or (bp in ('LiquidFlask','Waterskin') and f(b,'InInventory')==a['pid']))],flush=True)
def visit(w,src):
 start(w,src)
 try:
  inventory(src);d=approach(w,'17564');print('DIRECTION',d,flush=True);n.archive(w,w+'-near');inventory(w+'-near');rows=look(w,d,'trough');capture(w,'trough-menu');game(w)
  pack(w);select(w,'liquid flask');print('FLASK',itemopts(w),flush=True);capture(w,'pack-menu');game(w);n.archive(w,w+'-cancel');inventory(w+'-cancel')
 finally:n.step(w,'quit')
if __name__=='__main__':visit('spring-visit',src)
