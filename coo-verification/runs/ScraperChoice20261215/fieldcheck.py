from air import *
from peat import row
origin='../AshBedChoice20261201/ash-scale'
def details(path):
 a=read(r/path);f=a['field_ref'];p=a['pid'];print(path,a['metadata']['Turn'],a['cells'][p],[(i,bp,f(b,'Capacity'),f(b,'Available'),f(b,'StackCount')) for k,(i,bp,b) in a['entries'].items() if i in ('2383','2384','2385','2386') or (f(b,'InInventory')==p and ('Scale' in bp or 'craper' in bp))],flush=True)
def look(w,label):
 pack(w);select(w,'scraper');print(label,itemopts(w),flush=True);capture(w,label);game(w)
def walk(w):
 start(w,origin)
 try:
  n.step(w,'rep 2 S;wait 0.26');log(w);n.archive(w,'between');details('between');look(w,'original')
  for d,k in [('Numpad3','vent'),('Numpad9','ash')]:
   rows=n.cm(w,d,k);print(k,rows[:22],flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':walk('walk')
