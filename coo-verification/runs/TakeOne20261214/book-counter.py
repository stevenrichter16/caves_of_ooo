from browse import *
w='book-compare';start(w,'book-on-ground')
try:
 n.step(w,'tap G;wait .2');game(w);pack(w);select(w,'god recipe book')
 print(n.snap(w,'book-row')[-10:],flush=True)
 n.cmd(r/'play.py','pick',w,'read recipe book');game(w);n.archive(w,'book-read')
 print(state(w).splitlines()[:8],flush=True)
finally:n.step(w,'quit')
