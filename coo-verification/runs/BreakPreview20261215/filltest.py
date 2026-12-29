from trough import *
near='spring-visit-near'
def check(src, time, volume):
 a=read(r/src); f=a['field_ref']; inventory(src)
 assert a['metadata']['Turn']==time and a['cells'][a['pid']]==(22,15)
 assert any(i=='9873' and f(b,'InInventory')==a['pid'] and f(b,'Volume')==volume for i,bp,b in a['entries'].values())
 assert at(a,'DroversTrough',(21,16))=='17564'
 assert any(i=='17564' and f(b,'Stock')==-1 for i,bp,b in a['entries'].values())
def branch(kind):
 w='draw-'+kind;src='draw-pack-after' if kind=='back' else near;start(w,src)
 try:
  if kind=='pack':
   pack(w);select(w,'liquid flask');choose(w,'draw 8 water')
   print('HINT',capturetext(w,'fill')[-409:],flush=True);n.step(w,'tap Enter;wait 0.4')
  else:
   rows=look(w,'Numpad1','spring')
   if kind=='back':assert not any('draw 8' in s for s in rows)
   else:n.pick(w,rows,'draw 8 water' if kind=='world' else 'drink water here')
  watch(w);game(w);n.archive(w,w+'-after')
  check(w+'-after',4470 if kind=='drink' else 4480,4 if kind=='drink' else 12)
  if kind=='back':
   pack(w);select(w,'liquid flask');print('RETURN',itemopts(w)[:4],flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 for k in ['pack','world','back','drink']:
  branch(k)
