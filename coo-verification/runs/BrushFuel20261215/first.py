from air import *
from peat import capturetext,row
origin='../TineWeirCatchChoice20261213/new-catch'
def notes(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];print(src,a['metadata']['Turn'],a['cells'][p],[(i,bp,f(b,'LastNetCast'),f(b,'Capacity'),f(b,'Available')) for k,(i,bp,b) in a['entries'].items() if (f(b,'LastNetCast') or -1)>0 or ('Net' in bp or 'Perch' in bp) and f(b,'InInventory')==p],flush=True)
def bank(w,label):
 rows=n.cm(w,'W',label+'-c');print(label,rows[:21],flush=True)
 if any('cast net' in t.lower() for t in rows):row(w,rows,'cast net',label+'-why')
 game(w)
def net(w,label):
 pack(w);print([t for t in inventory_rows(w) if 'net' in t.lower()])
 select(w,'knotflax cast net');print(itemopts(w),flush=True);choose(w,'cast net');print(capturetext(w,label+'-item')[-310:],flush=True);game(w)
def play(w):
 start(w,origin)
 try:
  notes(origin);bank(w,'early')
  n.step(w,'rep 118 Numpad5;wait 0.3');log(w);n.archive(w,'late');notes('late');bank(w,'late');net(w,'late')
 finally:n.step(w,'quit')
if __name__=='__main__':play('baseline')
