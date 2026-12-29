from drive import *
def cm(w,d,n):
 step(w,'tap C;tap '+d+';wait 0.22')
 return snap(w,n)
def pick(w,rows,term):
 return step(w,'tap '+key(rows,term)+';wait 0.3')
def just(w,d,n,term):
 rows=cm(w,d,n);print([t for t in rows if len(t)>1]);return pick(w,rows,term)
