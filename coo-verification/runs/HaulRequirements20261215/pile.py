from rope import *
def pile(w,src):
 start(w,src)
 try:
  rows=look(w,'D','east');n.pick(w,rows,'everything here');print(capturetext(w,'items')[:450]);print(n.__file__,flush=True)
  print(n.rows(w) if hasattr(n,'rows') else 'none')
  n.step(w,'tap A;wait 0.34');print(capturetext(w,'anchor')[:450]);n.step(w,'tap X;wait 0.34');print(capturetext(w,'reader')[:600]);watch(w)
 finally:n.step(w,'quit')
if __name__=='__main__':pile(sys.argv[1],sys.argv[2])
