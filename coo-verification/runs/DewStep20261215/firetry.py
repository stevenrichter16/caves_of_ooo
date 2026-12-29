from verifyvent import *
source='../VentDirection20261215/trial-opening'
def look(w,d,s):
 rows=n.cm(w,d,s);print(s,' '.join(l for l in rows if len(l)!=1)[:960],flush=True);return rows
def use(w,rows,term):
 n.pick(w,rows,term);watch(w)
def visit(w,src=source,d='S'):
 start(w,src)
 try:
  for k,y in enumerate(('W','D','A','Numpad1','Numpad3','Numpad7','Numpad9')):
   look(w,y,'prior'+str(k));game(w)
  rows=look(w,d,'make');capture(w,'first-menu');use(w,rows,'build unlit');game(w)
  n.archive(w,w+'-built');rows=look(w,d,'built');capture(w,'built-menu')
  if any('stoke' in l for l in rows):
   use(w,rows,'stoke');print(n.snap(w,'fuel')[:23]);game(w);look(w,d,'fueled')
  game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':visit('trial')
