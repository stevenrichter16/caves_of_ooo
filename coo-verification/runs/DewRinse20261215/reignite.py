from top import *
w='again';start(w,'reserve-cooled')
try:
 n.step(w,'tap Period;wait 0.32');n.archive(w,'again-cold');stock('again-cold');a=look(w,'S','coldfire')
 if 'ignite' in ' '.join(a):n.pick(w,a,'ignite');a=menu(w,'options')
 if any('relight' in l for l in a):use(w,a,'relight');game(w);n.archive(w,'again-payload');stock('again-payload');look(w,'S','relit');capture(w,'used')
 game(w)
finally:n.step(w,'quit')
