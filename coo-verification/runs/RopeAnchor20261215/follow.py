from press import *
def lights(src):
 a=read(r/src);pid=a['pid'];f=a['field_ref']
 def fuel(b):
  return round(struct.unpack('<f',struct.pack('<i',f(b,'FuelMass')))[0],3)
 t={i:(fuel(b),f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if bp=='Torch' and f(b,'InInventory')==pid}
 print('lights',src,t,flush=True);return t
def inspect_oil(w,src,paid):
 start(w,src)
 try:
  rows=look(w,'W','check');assert any('0 ready' in row for row in rows),rows
  game(w);n.archive(w,w+'-unchanged')
  assert bench(w+'-unchanged')==bench(src)
  n.step(w,'tap S;wait 0.32');watch(w);game(w)
  pack(w);select(w,'lamp oil');actions=itemopts(w);print('items',actions[:18],flush=True);capture(w,'choose-refill')
  choice=next((t for t in actions if 'refill' in t.lower()),None)
  if not choice:return
  choose(w,choice);capture(w,'refill')
  if paid:
   n.step(w,'tap Enter;wait 0.36');watch(w);game(w);n.archive(w,w+'-used')
   bench(w+'-used');lights(src);lights(w+'-used')
   n.step(w,'tap F2;wait 0.26');print('fuel log',capturetext(w,'fuel')[-403:])
 finally:n.step(w,'quit')
if __name__=='__main__':inspect_oil(sys.argv[1],sys.argv[2],True)
