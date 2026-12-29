from checkaim import *
w='before'
start(w,src)
try:
 pack(w);select(w,'healing tonic');choose(w,'drink');capture(w,'old-drink');print((r/w/'old-drink.labels.txt').read_text()[-445:],flush=True)
 game(w);n.archive(w,w+'-cancel');assert proof(w+'-cancel')==proof(src)
finally:n.step(w,'quit')
