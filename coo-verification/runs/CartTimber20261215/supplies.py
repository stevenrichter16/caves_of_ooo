from salvage import *
w='stock'
start(w,'both-after')
try:
 pack(w);select(w,'salvaged timber');n.step(w,'tap Escape;wait 0.27')
 print(capturetext(w,'timber')[-650:],flush=True)
 assert save(w,'final')==profile('both-after')
finally:n.step(w,'quit')
w='decision-pack'
start(w,'intact')
try:
 opts=inspect_tool(w);choose(w,opts[0]);print(capturetext(w,'advice')[-360:],flush=True)
 assert save(w,'cancel')==profile('intact')
finally:n.step(w,'quit')
