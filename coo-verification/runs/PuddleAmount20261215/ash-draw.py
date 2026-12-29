from verifyrope import *
def resume(w,d,src):
 start(w,src)
 try:
  rows=look(w,d,'revisited');capture(w,'returned')
  n.pick(w,rows,'fill a vessel');print('fill',capturetext(w,'draw')[:632],flush=True)
  n.step(w,'tap Enter;wait 0.5');watch(w);game(w);n.archive(w,w+'-drawn')
  a=read(r/(w+'-drawn'));f=a['field_ref']
  print('held',[(i,bp,f(b,'Volume'))for k,(i,bp,b) in a['entries'].items()if bp=='LiquidFlask' and f(b,'InInventory')==a['pid'] and f(b,'Volume')])
  print('world',[(i,bp,a['cells'][k],f(b,'Volume'))for k,(i,bp,b) in a['entries'].items() if a['cells'].get(k) in [(48,5),(46,6)]])
  rows=look(w,d,'after');capture(w,'empty')
 finally:n.step(w,'quit')
if __name__=='__main__':
 resume('ash-draw','Numpad9','heat-water-after')
 resume('grass-draw','A','grass-water-after')
