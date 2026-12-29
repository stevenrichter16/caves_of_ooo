from tryit import *
def facts(src):
 a=read(r/src);f=a['field_ref'];pos=a['cells'][a['pid']]
 sand=sorted((i,bp,f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if bp in ('SilverSand','CoarseGrit') and f(b,'InInventory')==a['pid'])
 ground=sorted((i,bp,f(b,'Volume')) for k,(i,bp,b) in a['entries'].items() if a['cells'].get(k)==(46,20) and k!=a['pid'])
 status=(a['metadata']['Turn'],pos,sand,ground)
 print('facts',src,status,flush=True);return status
def walk(w,src):
 start(w,src)
 try:
  facts(src)
  rows=n.cm(w,'A','before-walk');print('ground',rows,flush=True);game(w)
  n.step(w,'tap A;wait 0.38');log(w)
  if state(w).startswith('input=Normal'):
   n.archive(w,w+'-stepped');facts(w+'-stepped')
 finally:n.step(w,'quit')
if __name__=='__main__':walk('walk-untreated',wet)
