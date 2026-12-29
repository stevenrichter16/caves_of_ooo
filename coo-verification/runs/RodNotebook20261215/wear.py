from pressfield import *
import sys
def checkhelmet(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];bottles=contents(src)
 hats=[(i,bp,f(b,'TurnsLeft'),b'EnhancementSteeped' in b,b'heat' in b) for (i,bp,b) in a['entries'].values() if bp=='LeatherCap' and b'EnhancementSteeped' in b]
 print('caps',hats,flush=True)
 return bottles,hats
def apply(w,src):
 start(w,src)
 try:
  prior=contents(src);pack(w);select(w,'liquid flask')
  for i in range(10):
   options=itemopts(w);print('flask',i,options[:3],flush=True)
   if any('coat leather cap (worn)' in q for q in options):
    choose(w,'coat leather cap (worn)');capture(w,'coat');click(w)
    n.archive(w,w+'-saved');now,hats=checkhelmet(w+'-saved')
    assert now[0][0]==prior[0][0]+10 and now[2]['2735'][0]==0 and now[2]['2734']==prior[2]['2734'] and len(hats)==1
    return
   n.step(w,'tap Escape;wait 0.2;tap Down;tap Enter;wait 0.25')
  raise RuntimeError('no cap action on the carried flasks')
 finally:n.step(w,'quit')
def check(w,src):
 start(w,src)
 try:
  n.archive(w,w+'-saved');assert checkhelmet(src)==checkhelmet(w+'-saved')
 finally:n.step(w,'quit')
if __name__=='__main__':
 w=sys.argv[1];src=sys.argv[2];apply(w,src);check(w+'-kept',w+'-saved')
