from plants import *
def facts(src):
 a=read(r/src);f=a['field_ref'];p=a['cells'][a['pid']]
 t=(a['metadata']['Turn'],p,sorted((i,bp,f(b,'StackCount') or 1) for k,(i,bp,b)in a['entries'].items() if bp in ('Hatchet','SalvagedTimber') and f(b,'InInventory')==a['pid'] or i in ('82656','71839') and k in a['cells']))
 print('facts',src,t,flush=True);return t
def inspect(w,name):
 pack(w);select(w,'hatchet');choose(w,'Examine')
 n.step(w,'tap Enter;wait 0.26');capture(w,name);txt=(r/w/(name+'.labels.txt')).read_text()
 print('read',name,txt.split('USE & MECHANICS')[0],flush=True);game(w)
 return " ".join(txt.split())
def cut(w,src):
 start(w,src)
 try:
  before=facts(src)
  txt=inspect(w,'hatchet')
  assert 'chop for timber (3)' in txt and 'southeast' in txt
  rows=n.cm(w,'Numpad3','tree');capture(w,'tree-world')
  print('world',rows,flush=True);game(w);n.archive(w,w+'-cancelled');assert facts(w+'-cancelled')==before
  rows=n.cm(w,'Numpad3','tree-again');n.pick(w,rows,'chop for timber (3)');log(w);game(w)
  n.archive(w,w+'-cut');paid=facts(w+'-cut');assert paid[0]==before[0]+10
  assert not any(i=='82656' for i,bp,c in paid[2])
  assert sum(c for i,bp,c in paid[2] if bp=='SalvagedTimber')==5
 finally:n.step(w,'quit')
def reload(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-resaved')
  assert facts(w+'-resaved')==facts(src)
  txt=inspect(w,'after')
  assert 'chop for timber (3)' not in txt
  rows=n.cm(w,'Numpad3','stump');print('after',rows)
  assert 'chop for timber (3)' not in rows
 finally:n.step(w,'quit')
def hollow(w,src):
 start(w,src)
 try:
  key=approach(w,'71839');n.archive(w,w+'-beside');facts(w+'-beside')
  print('direction',key);txt=inspect(w,'hollow')
  rows=n.cm(w,key,'log-world');print('log world',rows,flush=True)
  assert 'spill' in txt.lower() and 'chop for timber (1)' in txt
  n.step(w,'tap Down;wait 0.25');capture(w,'highlight')
  hint=(r/w/'highlight.labels.txt').read_text();print('hint',hint,flush=True)
  assert 'spills' in hint and 'ground' in hint
  game(w);n.archive(w,w+'-cancelled');assert facts(w+'-cancelled')==facts(w+'-beside')
 finally:n.step(w,'quit')
if __name__=='__main__':
 import traceback
 for fn,w,s in [(cut,'grove','../WaterFromPack20261214/grove-walk-beside'),(reload,'back-in-grove','grove-cut'),(hollow,'peat-log','../WaterFromPack20261214/final-traveler-copy')]:
  if (r/s).is_dir():
   try:fn(w,s)
   except Exception:traceback.print_exc()
