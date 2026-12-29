from porch import *
w='restart';openat(w,'inside-checkpoint');log(w);log(w,'tap W')
a=reveal(w,'W','resume');print(a[:18])
log(w,'tap '+n.key(a,'open door'));trace(w)
log(w,'tap S');trace(w)
for j in range(16):
 if 'phase=Delivered' in (r/w/'order.txt').read_text().splitlines()[-1]:break
 log(w,'tap Period')
 if j==0:n.step(w,'scene out')
rest(w,'released')
