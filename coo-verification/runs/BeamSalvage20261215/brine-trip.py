from cost import *
def trip(w):
 src='../CaveStairs20261215/linked-below'
 start(w,src)
 try:
  n.walk(w,src,75,19,w+'-near');watch(w);stock(w+'-near')
  rows=look(w,'D','brine');capture(w,'inspect')
  assert any('brine' in t.lower() for t in rows)
  assert not any('light the surface' in t.lower() for t in rows)
  game(w);pack(w);select(w,'torch');print('torch',itemopts(w));assert not any('light the surface east' in t.lower()for t in itemopts(w))
 finally:n.step(w,'quit')
if __name__=='__main__':trip('beside-brine')
