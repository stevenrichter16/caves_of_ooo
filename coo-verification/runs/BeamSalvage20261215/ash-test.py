from verifyrope import *
src='../ScraperChoice20261215/spent'
def ash(w,d):
 start(w,src)
 try:
  rows=look(w,d,'before');n.pick(w,rows,'pour')
  n.step(w,'tap Down;tap Right;wait 0.3');print(capturetext(w,'one')[-355:]);n.step(w,'tap Enter;wait 0.6');watch(w);game(w);n.archive(w,w+'-after')
  a=read(r/(w+'-after'));f=a['field_ref']
  print('held',[(i,bp,f(b,'Volume'))for k,(i,bp,b) in a['entries'].items()if bp=='LiquidFlask' and f(b,'InInventory')==a['pid'] and f(b,'Volume')])
  print('world',[(i,bp,a['cells'][k],f(b,'Volume'))for k,(i,bp,b) in a['entries'].items() if a['cells'].get(k) in [(48,5),(46,6)]])
  rows=look(w,d,'after');capture(w,'afterwater')
  if 'examine'in rows: n.pick(w,rows,'examine');print('examine',capturetext(w,'reader')[:620])
  game(w);n.step(w,'tap F2;wait 0.32');print('log',capturetext(w,'log')[-544:])
 finally:n.step(w,'quit')
if __name__=='__main__':
 ash('heat-water','Numpad9')
 ash('grass-water','A')
