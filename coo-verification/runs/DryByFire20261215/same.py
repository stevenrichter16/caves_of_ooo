from heatplay import *
# Replay the exact last save before selecting the torch, now using C instead.
w='same-fire'
src='compare-bag-before'
start(w,src)
try:
 a=status(src)
 rows=n.cm(w,'A','fire')
 print('choices',rows[:13])
 n.step(w,'rep 2 Down;wait 0.2')
 print('c',capturetext(w,'choice')[:380])
 n.pick(w,rows,'dry torch')
 print('result',state(w)[:324]);game(w)
 n.archive(w,w+'-paid');b=status(w+'-paid')
finally:n.step(w,'quit')
start(w+'-new',w+'-paid')
try:
 c=w+'-new';n.archive(c,w+'-kept');assert b==status(w+'-kept');inspect(c)
finally:n.step(w+'-new','quit')
def dryout(v):
 t,f=v
 return t[:6]+t[7:]+tuple(f)
assert dryout(b)==dryout(status('compare-bag-kept'))
print('matched tick, exact item, moisture, fuel, custody, position, zone, temperature and fire. Bleeding rolls excluded.')
