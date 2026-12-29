from pressfield import *
import sys
def inspectbook(w):
 start(w,trial)
 try:
  pack(w);select(w,'god recipe book');print(itemopts(w))
  if any('read' in l.lower() for l in itemopts(w)):
   choose(w,'read');n.step(w,'tap Enter;wait 0.38');watch(w)
  game(w);n.archive(w,w+'-learned')
  pack(w);print(n.step(w,'rep 3 Tab;wait 0.25;tap P;wait 0.33')[:215])
  labels=n.snap(w,'recipes');print('RECIPES',labels[:47],flush=True)
  if any('Alchemy supplies' in s for s in labels):
   categories=[s for s in labels if any(n in s for n in ('Food','Field supplies','Alchemy supplies','Materials','Storage','Reclamation','Tinkering','Equipment work','Camp gear','Tools'))]
   print('categories',categories)
  game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':inspectbook(sys.argv[1])
