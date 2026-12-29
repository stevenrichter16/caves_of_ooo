from beam import *
src='beam-check-beside'
def conditions(src):
 a=read(r/src);f=a['field_ref'];p=a['pid'];entries=a['entries'];t=next(k for k,(i,bp,b)in entries.items() if i=='7181' and bp=='FallenBeam')
 x=(a['metadata']['Turn'],a['cells'][p],a['cells'][t],f(entries[t][2],'Dragger')==p,sorted((i,bp,f(b,'StackCount'))for i,bp,b in entries.values() if f(b,'InInventory')==p and bp in ('Hatchet','SalvagedTimber')))
 print(src,x,flush=True)
 return x
def pull(w):
 start(w,src)
 try:
  base=conditions(src);assert base[:3]==(3610,(28,2),(28,1))
  rows=look(w,'W','held-before');n.pick(w,rows,'haul');watch(w);game(w)
  rows=look(w,'W','gripped');assert 'let go' in rows;game(w);n.archive(w,w+'-held');held=conditions(w+'-held')
  n.step(w,'tap S;wait 0.32');watch(w);game(w);n.archive(w,w+'-pulled');moved=conditions(w+'-pulled')
  assert moved[1:3]==((28,3),(28,2)) and moved[-1]==held[-1]==base[-1]
  rows=look(w,'W','moved');n.pick(w,rows,'let go');watch(w);game(w);n.archive(w,w+'-released');conditions(w+'-released')
 finally:n.step(w,'quit')
def see(w,src):
 start(w,src)
 try:
  rows=look(w,'W','revisited')
  assert 'haul' in rows and 'let go' not in rows;game(w)
  n.archive(w,w+'-check');assert conditions(src)==conditions(w+'-check')
 finally:n.step(w,'quit')
if __name__=='__main__':
 pull('beam-haul');see('beam-return','beam-haul-released')
