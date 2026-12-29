from hollow import *
w='try-store'
start(w,src)
try:
 m=look(w,'D','east');n.pick(w,m,'open');n.step(w,'tap Right;wait 0.3');s=n.snap(w,'store');print('store',s[:60],flush=True)
 if any('rough field haft' in v for v in s):
  n.pick(w,s,'rough field haft');watch(w);print('after',n.snap(w,'after')[:18],flush=True);game(w);n.archive(w,'put-away')
finally:n.step(w,'quit')
