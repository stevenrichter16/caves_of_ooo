from pressfield import *
import sys
def check(src):
 a=read(r/src);f=a['field_ref'];p=a['pid'];pos=a['cells'][p]
 trace={i:(a['cells'].get(k),f(b,'InInventory')==p,f(b,'Volume'),b'heat-proofing' in b,b'Garden water' in b) for k,(i,bp,b) in a['entries'].items() if i in ['2734','2735'] or bp=='LiquidFlask' and a['cells'].get(k)==pos}
 print('IDENTITY',checkpoint(src),trace,flush=True);return trace
def drop(w,term):
 pack(w);select(w,'liquid flask')
 for i in range(9):
  rows=itemopts(w)
  if any(term in t for t in rows):
   print('BOTTLE',term,rows[:3],rows[-5:],flush=True)
   choose(w,'drop');n.step(w,'tap Enter;wait 0.47');game(w);watch(w);return
  n.step(w,'tap Escape;wait 0.15;tap Down;tap Enter;wait 0.23')
 raise RuntimeError(term)
def view(w):
 rows=look(w,'Period','top')
 if any('everything here' in l.lower() for l in rows):
  n.pick(w,rows,next(l for l in rows if 'everything here' in l.lower()))
  print('PILE',n.snap(w,'bottles'),flush=True)
 game(w);n.step(w,'tap G;wait 0.34');print('G',n.snap(w,'pickup')[:25],flush=True);watch(w);game(w)
def visit(w,src):
 start(w,src)
 try:
  check(src);drop(w,'drink water (1/12)');n.archive(w,w+'-one');a=check(w+'-one');assert not a['2734'][1]
  rows=look(w,'Period','one');game(w)
  drop(w,'coat leather cap (worn)');n.archive(w,w+'-two');b=check(w+'-two');assert not b['2735'][1];view(w)
 finally:n.step(w,'quit')
if __name__=='__main__':visit(sys.argv[1],'bottle-caught')
