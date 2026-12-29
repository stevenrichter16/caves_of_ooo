from refitplay import *
w='trace-at-bench'
openat(w,'shifted')
t=now(w)
a=reveal(w,'W','bench-actions');print('bench actions',a[:30],flush=True)
leave(w)
a=inv(w,'workroom','held-paper');print('paper actions',a[-16:],flush=True)
leave(w)
assert t==now(w)
closebuild(w)
