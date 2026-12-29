from first import *
def check(prefix,label,phrase):
 text=(r/prefix/(label+'.labels.txt')).read_text();assert phrase in text,(phrase,text[-180:])
def data(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];fish=[(i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if ('Perch' in bp or 'Net' in bp) and f(b,'InInventory')==p]
 anchor=next((f(b,'LastNetCast'),f(b,'Available'),f(b,'LastTick')) for i,bp,b in a['entries'].values() if i=='11971')
 value=(a['metadata']['Turn'],a['cells'][p],anchor,sorted(fish));print(src,value,flush=True);return value
def prove(w):
 start(w,origin)
 try:
  bank(w,'early');n.step(w,'rep 59 Numpad5;wait 0.24');bank(w,'middle');check(w,'middle-why','half a day')
  n.step(w,'rep 59 Numpad5;wait 0.25');n.archive(w,'nearly')
  assert data('late')==data('nearly')
 finally:n.step(w,'quit')
 f=w+'-reloaded';start(f,'nearly')
 try:
  bank(f,'late');check(f,'late-why','very soon');net(f,'late');check(f,'late-item','very soon');n.archive(f,'back')
  assert data('back')==data('nearly')
  n.step(f,'tap Numpad5;wait 0.28');rows=n.cm(f,'W','rising');assert 'fish rings' in str(rows)
  row(f,rows,'cast net','rings');n.pick(f,rows,'cast net');game(f);log(f);n.archive(f,'caught');t,xy,anchor,stuff=data('caught');assert t==9470 and anchor[0]==9460 and sum(c for i,bp,c in stuff if bp=='LakePerch')==2
 finally:n.step(f,'quit')
 k=w+'-kept';start(k,'caught')
 try:
  n.archive(k,'after-continue');assert data('after-continue')==data('caught')
  bank(k,'deep')
 finally:n.step(k,'quit')
if __name__=='__main__':prove('shore')
