from natural import *
def info(src):
 a=read(r/src);f=a['field_ref'];pool=a['entries'];p=a['pid'];meta=a['metadata']
 c=entities(a,'Glowmaw')
 b=next(b for i,bp,b in pool.values() if i=='68556')
 def flag(t):
  tag=a['string'](t)
  i=b.index(tag)
  return b[i+len(tag)]
 return dict(turn=meta['Turn'],hp=meta['HPSummary'],cell=a['cells'][p],glow=c,visible=flag('Visible'),dropped=flag('HasDropped'),light=b'LightSourcePart' in b,items=sorted((i,bp,f(raw,'StackCount') or 1) for i,bp,raw in pool.values() if f(raw,'InInventory')==p),worn=sorted((i,bp) for i,bp,raw in pool.values() if f(raw,'Equipped')==p))
def resume(base):
 w='re-'+base
 s=base+'-first'
 start(w,s)
 try:
  z=shot(w,'returned','observe-ceiling')
  n.archive(w,w+'-again')
  one=info(s);two=info(w+'-again')
  assert one==two,(one,two)
  out=shot(w,'reply','tap Period;wait .4')
  print([k[:137] for k in out.splitlines() if k.startswith('log:')][-4:],flush=True)
  if out.startswith('input=Normal'):
   n.archive(w,w+'-next')
   (r/w/'compared.json').write_text(json.dumps([one,two,info(w+'-next')],indent=2))
 finally:n.step(w,'quit')
if __name__=='__main__':
 for name in sys.argv[1:]:resume(name)
