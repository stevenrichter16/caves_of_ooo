from prev import *
w='other-final';start(w,'../CarriedCatch20261215/land-kept')
try:
 pack(w);select(w,'lake perch');choose(w,'cook this stack');print(capturetext(w,'cook')[-244:]);n.step(w,'tap Down;wait 0.22');print(capturetext(w,'salt')[-269:]);game(w)
finally:n.step(w,'quit')
w='empty-final';start(w,'continued')
try:
 locate(w);choose(w,'examine');n.step(w,'tap Enter;wait 0.33');print(capturetext(w,'empty')[:711]);game(w)
finally:n.step(w,'quit')
