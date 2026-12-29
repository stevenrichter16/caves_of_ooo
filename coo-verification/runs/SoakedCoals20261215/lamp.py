from fires import *
def oil(src):
 a=read(r/src);f=a['field_ref'];x,y=a['cells'][a['pid']]
 print(src,(x,y),a['metadata']['Turn'],[(i,bp,f(b,'StackCount')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid'] and bp in ['LampOil','FireMoss','FlintStriker','SalvagedTimber','PaleSalt','WardOil']],[(bp,c)for t,(i,bp,b) in a['entries'].items()if(c:=a['cells'].get(t)) and max(abs(c[0]-x),abs(c[1]-y))<=1],flush=True)
if __name__=='__main__':
 for src in ['../WardOil20261214/'+z for z in ('at-still','bought-oil','still-final','tally-oil')]:
  if list((r/src).glob('*/Quick.sav.gz')):oil(src)
def near(w,src,d,build=False):
 start(w,src)
 try:
  if build:
   rows=look(w,d,'bank');use(w,rows,'build unlit');game(w);n.archive(w,w+'-built');oil(w+'-built')
  rows=look(w,d,'here')
  if any('fuel fire' in l for l in rows):n.pick(w,rows,'fuel fire');a=menu(w,'offer')
  capture(w,'lamp-options');game(w)
 finally:n.step(w,'quit')
