from hut import *
for w,rot in [('east',1),('clean',0)]:
 hut(w,rot)
 sleep(1)
 revisit(w+'return',w,rot)
