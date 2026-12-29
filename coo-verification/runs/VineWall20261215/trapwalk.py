from catch import *
src='../SecureStumpPlay20261128/archives/BoxAt8460'
def info(src):
 a=read(r/src);f=a['field_ref']
 print('status',src,a['metadata']['Turn'],a['metadata']['HPSummary'],a['cells'][a['pid']],[(i,bp,a['cells'].get(k),f(b,'Held'),f(b,'LastTick'),f(b,'Available'),f(b,'InInventory')==a['pid']) for k,(i,bp,b) in a['entries'].items() if (k in a['cells'] or f(b,'InInventory')==a['pid']) and ('Trap' in bp or 'Perch' in bp or b'FishStockPart' in b)],flush=True)
def takeup(w):
 start(w,src)
 try:
  info(src)
  rows=n.cm(w,'D','standing');print('ground',rows[:31],flush=True);capturetext(w,'installed')
  n.pick(w,rows,'manage fitting');rows=n.snap(w,'manage');print('manage',rows,flush=True)
  n.pick(w,rows,'take up');n.step(w,'wait 0.42');log(w);assert 'hp=0 ' not in state(w);game(w)
  n.archive(w,w+'-held');info(w+'-held')
  pack(w);print('pack', [x for x in inventory_rows(w) if 'trap' in x.lower()],flush=True)
  select(w,'fish trap');print('actions',itemopts(w),flush=True);capturetext(w,'carried')
 finally:n.step(w,'quit')
if __name__=='__main__':takeup('before')
