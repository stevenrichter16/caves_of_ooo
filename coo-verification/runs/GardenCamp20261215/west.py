from lift import *
def original(w,src):
 start(w,src)
 try:
  n.step(w,'tap G;wait 0.35');log(w);back(w);save(w,'after-torch')
  rows=look(w,'D','original');back(w);checkpack(w,'camp still');back(w)
 finally:n.step(w,'quit')
if __name__=='__main__': original('torch','lift-tilled')
