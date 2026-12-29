from baseline import *
w='iron-lock-scout';src='../PackStorageCategories20261214/key-in-satchel'
start(w,src);n.step(w,'tap LeftShift Comma;wait .5;rep 6 A;rep 7 S;wait .35;tap LeftShift Period;wait .65')
print(state(w)[:240],flush=True);assert 'zone=Overworld.10.9.0' in state(w)
d=approach(w,'55505');print('beside chest',d,state(w)[:300],flush=True);n.archive(w,'iron-box-doorstep')
menu=n.cm(w,d,'world-menu');print(menu,flush=True)
if any('unlock' in s.lower() for s in menu):
 n.pick(w,menu,'unlock');print(state(w)[:650],flush=True);game(w);n.archive(w,'bag-key-attempt')
n.step(w,'quit')
