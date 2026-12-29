from replay import *
src='../CaveStairs20261215/descend-below'
def shot(w,tag,k):
 n.step(w,k+';wait .35;scene '+tag)
 s=state(w)
 (r/w/(tag+'.txt')).write_text(s)
 print(tag,s.splitlines()[0:2], [x[:127] for x in s.splitlines() if 'glowmaw' in x.lower()][:4],flush=True)
 return s
def go(w):
 start(w,src)
 try:
  c=shot(w,'approach','rep 8 A;rep 4 Numpad7;rep 2 A;rep 5 Numpad7')
  if not c.startswith('input=Normal') or 'at=21,3 ' not in c:return
  n.archive(w,w+'-approach')
  a=shot(w,'look','tap L;wait .25;rep 3 W')
  b=shot(w,'first','tap Escape;wait .27;tap W;wait .45')
  if b.startswith('input=Normal'):
   n.archive(w,w+'-first')
   shot(w,'reply','tap F2;wait .2')
   capture(w,'report')
 finally:n.step(w,'quit')
if __name__=='__main__':go(sys.argv[1])
