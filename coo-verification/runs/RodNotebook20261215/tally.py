from stacklight import *
def entry(src):
 a=read(r/src);f=a['field_ref'];p=a['pid']
 print('TALLY',src,a['metadata']['Turn'],a['cells'][p],[(i,bp,a['cells'].get(k),f(b,'InInventory'))for k,(i,bp,b)in a['entries'].items() if i=='2071'],'read',a['raw'].count(b'document_read.waysite-drover-3'),flush=True)
def inspect(w):
 start(w,source)
 try:
  entry(source);n.step(w,'tap Numpad3;rep 3 D;tap Numpad3;tap Numpad1;wait 0.42');watch(w);n.archive(w,'near-'+w);entry('near-'+w)
  assert read(r/('near-'+w))['cells'][read(r/('near-'+w))['pid']]==(19,18)
  a=look(w,'A','ground');print(a[:28],flush=True)
  if any('read'==k.lower() for k in a):
   n.pick(w,a,'read');print('READ',n.snap(w,'opened')[:5],flush=True);game(w);n.archive(w,'read-'+w);entry('read-'+w)
  else:game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':inspect('at-tally')
