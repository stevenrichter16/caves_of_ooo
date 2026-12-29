from peat import *
first='../SillHearthField20261127/archives/EarnedClay'
second='../WorldWater20261214/free-cold'
vial='../WritingVialReturn20261213/returned-shell'
def status(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];pk=[(i,bp,f(b,'Charges') if bp and 'skin' in bp.lower() else f(b,'Volume')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and ('flask' in bp.lower() or 'skin' in bp.lower() or 'vial' in bp.lower())]
 claim=next(b for i,bp,b in a['entries'].values() if i=='repair-cultivation:allotment-notice')
 v=(a['metadata']['Turn'],a['cells'][p],a['metadata']['HPSummary'],pk,f(claim,'LastWindow'),f(claim,'Spent'))
 print('status',src,v,flush=True);return v
def same(w,src):
 start(w,src)
 try:
  status(src);d=approach(w,'7198');print('dir',d,flush=True)
  log(w);n.archive(w,w+'-edge');status(w+'-edge')
  rows=n.cm(w,d,'frame');print(rows[:32],flush=True);game(w)
  pack(w);print([z for z in inventory_rows(w) if 'flask' in z.lower()],flush=True);select(w,'liquid flask');print('full',itemopts(w)[:15],flush=True)
  choose(w,'drink water');n.step(w,'tap Enter;wait 0.4');game(w);log(w)
  n.archive(w,w+'-one');status(w+'-one')
  rows=n.cm(w,d,'frame-one');print('frame-one',rows[:32],flush=True);game(w)
  pack(w);select(w,'liquid flask');print('pack-one',itemopts(w),flush=True);capture(w,'pack-one')
 finally:n.step(w,'quit')
if __name__=='__main__':same('before',first)
