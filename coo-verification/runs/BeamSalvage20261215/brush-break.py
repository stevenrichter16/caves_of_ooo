from fieldhaul import *
src='brush-edge-camp'
w='brush-break'
def info(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid'];print('check',src,a['metadata']['Turn'],a['cells'][pid],[(bp,c) for i,c,bp in entities(a,None) if c in [(6,6),(6,7)]],[(bp,f(b,'StackCount'))for i,bp,b in a['entries'].values() if f(b,'InInventory')==pid],flush=True)
start(w,src)
try:
 info(src)
 for i in range(4):
  rows=look(w,'Numpad9','before'+str(i))
  if 'break' not in rows:game(w);break
  n.pick(w,rows,'break');watch(w)
  if 'input=Normal\n' not in state(w):
   print('followup',n.snap(w,'confirm')[:19]);game(w);break
 rows=look(w,'D','fire');game(w);n.archive(w,w+'-after');info(w+'-after')
finally:n.step(w,'quit')
