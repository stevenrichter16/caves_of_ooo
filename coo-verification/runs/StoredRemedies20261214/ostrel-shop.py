from baseline import *
w='key-farmer-sale';start(w,'shopper-at-sill-farmer')
try:
 d=approach(w,'52942');menu=n.cm(w,d,'market-tile')
 if not any(s.lower()=='chat' for s in menu):
  n.pick(w,menu,'everything here');rows=n.snap(w,'people');print('People',rows,flush=True)
  n.pick(w,rows,'Ostrel');menu=n.snap(w,'ask-ostrel');print('Farmer',menu,flush=True)
 n.pick(w,menu,'chat');n.step(w,'wait 1.2');rows=n.dialog(w,'farmer')
 n.pick(w,rows,'Trade');n.step(w,'wait .3;tap Tab;wait .2');rows=n.snap(w,'selling');print(rows,flush=True)
finally:n.step(w,'quit')
