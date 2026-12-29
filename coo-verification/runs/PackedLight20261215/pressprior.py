from seedbaseline import *
w='press-prior';src='../VentDirection20261215/trial-opening'
start(w,src)
try:
 detail(src);pack(w);select(w,'ember-fruit');a=itemopts(w);print(a,flush=True);capture(w,'same-names')
 game(w);carried(w);game(w);n.archive(w,w+'-back');assert detail(w+'-back')==detail(src)
finally:n.step(w,'quit')
