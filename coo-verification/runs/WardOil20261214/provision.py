from quiet import *
def papers(w):
 rows=known(w,'52890','good-elder');rows=chooseLine(w,rows,'watch lantern','recipe-offer')
 rows=chooseLine(w,rows,'take the recipe','given');close(w)
def items(w,name):
 rows=n.snap(w,name);return rows
def do():
 w='oil-trip';close(w);travel(w,-6,9);n.archive(w,'liked-in-sill')
 print(state(w).splitlines()[:2],flush=True)
 rows=merchant(w,'52759');print('provisions',rows[:72],flush=True)
 rows=buyunits(w,'lamp oil',1,'base-lamp')
 print(rows[-8:],flush=True)
if __name__=='__main__':do()
