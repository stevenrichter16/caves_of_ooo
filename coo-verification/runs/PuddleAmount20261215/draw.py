from cost import *
w='pack-draw'
start(w,'take-oil-empty')
try:
 pack(w);select(w,'liquid flask');actions=itemopts(w);print(actions,flush=True)
 term=next(t for t in actions if 'fill' in t.lower() and 'oil' in t.lower())
 choose(w,term);capture(w,'ready');n.step(w,'tap Enter;wait 0.27');watch(w);game(w);n.archive(w,w+'-saved');stock(w+'-saved')
finally:n.step(w,'quit')
