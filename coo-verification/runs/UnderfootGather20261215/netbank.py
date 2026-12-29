from carrier import *
from peat import row
base='../ShoalReturn20261215/ready'
def checksave(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];m=a['metadata']
 stock=sorted([(a['cells'].get(k),i,bp,f(b,'Available'),f(b,'LastNetCast'),f(b,'LastTick')) for k,(i,bp,b) in a['entries'].items() if b'FishStock' in b and a['cells'].get(k)])
 bag=sorted([(i,bp,f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if ('Perch' in bp or 'Net' in bp) and f(b,'InInventory')==p])
 result=(m['Turn'],a['cells'][p],stock,bag);print('CHECK',src,result,flush=True)
 return result
def store(w,tag):
 game(w);n.archive(w,w+'-'+tag);return checksave(w+'-'+tag)
def point(w,key,tag):
 rows=n.cm(w,key,tag+'-c');print(tag,rows[:14],flush=True)
 assert any('cast net' in x.lower() for x in rows)
 return rows
def net(w,tag):
 pack(w);select(w,'knotflax cast net');opts=itemopts(w);print(tag,opts,flush=True)
 choose(w,'cast net');capture(w,tag);return opts
def before():
 w='before-bank';start(w,base)
 try:
  checksave(base)
  print('Single',net(w,'single'));game(w)
  n.step(w,'second-pond;wait 0.3');assert (r/w/'second-pond.txt').read_text().count('True')==12
  n.step(w,'tap A;wait 0.45');watch(w)
  a=store(w,'both');assert a[1]==(38,9)
  point(w,'W','north');game(w);point(w,'S','south');game(w)
  net(w,'mixed');game(w);assert store(w,'cancel')==a
 finally:n.step(w,'quit')
if __name__=='__main__':before()
