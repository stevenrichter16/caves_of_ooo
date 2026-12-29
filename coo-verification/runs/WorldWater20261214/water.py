from probe import *
import struct
def get(s):
 a=read(r/s); f=a['field_ref']
 def ff(body,key):
  v=f(body,key);return None if v==None else round(struct.unpack('<f',struct.pack('<i',v))[0],2)
 def rec(i,bp,b):return [i,bp,f(b,'Volume'),ff(b,'Temperature'),ff(b,'FuelMass'),b'BurningEffect' in b]
 res=[a['metadata']['Turn'], a['metadata']['HPSummary'],[rec(i,bp,b) for k,(i,bp,b) in a['entries'].items() if (i=='9873' or a['cells'].get(k)==tuple([a['cells'][a['pid']][0]+1,a['cells'][a['pid']][1]]))]]
 print(s,res,flush=True);return res
def inspect(w,src,choice):
 start(w,src)
 try:
  get(src)
  rows=n.cm(w,'D','start');print('menu',rows,flush=True)
  if choice in ('all','one'):
   n.pick(w,rows,'pour');print('pour',n.snap(w,'all'),flush=True)
   if choice=='one':n.step(w,'tap Right;wait 0.26')
   capture(w,'before');print(n.snap(w,'preview'),flush=True)
   n.step(w,'tap Enter;wait 0.46')
  else:n.pick(w,rows,choice)
  print('result',state(w)[:170],flush=True);log(w);game(w);n.archive(w,w+'-done');get(w+'-done')
  rows=n.cm(w,'D','after');capture(w,'result');print(rows,flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 for w,src,c in [('cart',lit,'douse'),('one',hearth,'one'),('all',hearth,'all')]:
  inspect(w,src,c)
