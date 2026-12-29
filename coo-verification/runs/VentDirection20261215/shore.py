from air import *
origin='../ScraperChoice20261215/water-bank'
def stats(src):
 a=read(r/src);f=a['field_ref'];b=a['player'];info=(a['metadata']['Turn'],a['cells'][a['pid']],a['metadata']['HPSummary'],sorted((i,f(body,'Volume')) for i,bp,body in a['entries'].values() if f(body,'InInventory')==a['pid'] and i in ('2233','2234','2235')),b'LiquidCoveredEffect' in b,b'WetEffect' in b)
 print(src,info,flush=True);return info
def bottles(w):
 pack(w);ls=[x for x in inventory_rows(w) if 'flask' in x.lower()];print(ls,flush=True);return ls
def look(w):
 start(w,origin)
 try:
  stats(origin);bottles(w);select(w,'liquid flask');print(itemopts(w)[:20],flush=True);game(w)
  n.step(w,'tap Numpad1;wait 0.3;tap D;wait 0.3');log(w);n.archive(w,'sample');stats('sample')
  print(n.cm(w,'Period','self')[:30],flush=True);game(w);bottles(w)
 finally:n.step(w,'quit')
if __name__=='__main__':look('study')
