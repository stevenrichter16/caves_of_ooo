from porch import *
for kind in ('closed','open','porch'):
 w='trial-'+kind
 book(w,kind)
 n.step(w,'scene offer')
 if kind != 'porch':
  leave(w)
  closebuild(w)
