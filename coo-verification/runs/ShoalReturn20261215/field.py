from pathlib import Path
import navigate as n,sys,re,json
r=n.r
def read(src):
 a={};sys.argv=['',str(src)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a);return a
def entities(a,bp):
 return [(i,c,b) for k,(i,b,bod) in a['entries'].items() if (c:=a['cells'].get(k)) and (bp is None or bp==b)]
def at(a,bp,coord):
 return next(i for i,c,b in entities(a,bp) if c==coord)
def state(w):
 return (r/w/'state.txt').read_text()
def log(w):
 print('\n'.join(state(w).splitlines()[:2]+[t[:240] for t in state(w).splitlines() if t.startswith(('log:','see:'))][:5]),flush=True)
def capture(w,name):
 n.step(w,'labels directions-read')
 import shutil
 for ext in ['.labels.txt','.png']:
  p=r/w/('directions-read'+ext)
  if p.is_file():shutil.copyfile(p,r/w/(name+ext))
def approach(w,ident):
 n.w=w;return n.seek(ident)
def snap_save(w,name):n.archive(w,name);return read(r/name)
def mineral(a):
 p=a['pid'];f=a['field_ref'];return sorted((i,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if bp=='Tepuibone' and f(b,'InInventory')==p)
