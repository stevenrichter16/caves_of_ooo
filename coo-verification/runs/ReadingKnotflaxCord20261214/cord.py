from browse import *
def show(w,src,comparison=False):
 start(w,src)
 try:
  pack(w);select(w,'knotflax cord');qq=n.snap(w,'actions');print('actions',qq,flush=True)
  n.cmd(r/'play.py','pick',w,'Examine');q=n.snap(w,'cord-front');txt=' '.join(q).lower();print('front',q,flush=True)
  assert 'fish rings' in txt and 'fish trap' in txt and 'snare' in txt,txt
  if comparison:assert 'one coil sets' in txt
  else:assert '1 coil' in txt and 'can catch you' in txt and 'one coil sets' not in txt
  capture(w,'weigh-the-choices')
  n.step(w,'tap Tab;wait .2');q=n.snap(w,'long-instructions');print('detail',q,flush=True); allq=' '.join(q).lower()
  for i in range(6):
   if 'companions can be caught' in allq or 'next page' not in allq:break
   n.step(w,'tap Right;wait .18');allq+=' '+' '.join(n.snap(w,'details-'+str(i))).lower()
  if not comparison:assert 'companions can be caught' in allq,allq
  game(w);n.archive(w,w+'-inspected')
  a=read(r/src);b=read(r/(w+'-inspected'))
  def cord(x):
   f=x['field_ref'];return sorted((i,f(v,'StackCount') or 1) for i,bp,v in x['entries'].values() if bp=='KnotflaxCord' and f(v,'InInventory')==x['pid'])
  assert cord(a)==cord(b) and a['metadata']['Turn']==b['metadata']['Turn'];print('continued stock',cord(b),b['metadata']['Turn'],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':show(sys.argv[1],sys.argv[2],len(sys.argv)>3)
