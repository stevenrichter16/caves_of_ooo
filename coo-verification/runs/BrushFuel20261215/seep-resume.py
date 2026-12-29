from cost import *
def resume(w,src):
 start(w,src)
 try:
  rows=look(w,'D','again');capture(w,'resume')
  game(w);n.archive(w,w+'-kept');costs(w+'-kept')
 finally:n.step(w,'quit')
if __name__=='__main__':resume(*sys.argv[1:])
