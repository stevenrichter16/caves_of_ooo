from direct import *
w=wb
try:
 game(w);n.archive(w,'stored');readfuel('stored')
 a=feed(w,'D');print('fuel rows',a[:26],flush=True)
 row(w,a,'camp box','from-box');n.step(w,'tap Enter;wait 0.28');watch(w);game(w);n.archive(w,'from-box');readfuel('from-box')
finally:n.step(w,'quit')
w='box-continued'
start(w,'from-box')
try:
 n.archive(w,'box-continued-again');readfuel('box-continued-again');look(w,'D','east');capture(w,'after');game(w)
finally:n.step(w,'quit')
