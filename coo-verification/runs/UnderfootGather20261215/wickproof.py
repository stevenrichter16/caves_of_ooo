import sys
args=list(sys.argv)
from wicktrial import *
def main(w,term,prefix):
 if term=='return':
  test=prefix+'-moss-lit'
  start(w,test)
  try:
   assert now(w,'kept')==saved(test)
   rows=opts(w,'kept')
   assert 'extinguish wickrush candle' in rows and any('47 turns' in l for l in rows)
   n.pick(w,rows,'extinguish')
   assert 'You extinguish the wickrush candle.' in state(w)
   assert now(w,'out')==saved('before-moss-out')
   rows=opts(w,'out');assert any('0 turns' in l for l in rows)
   assert any('23.5/24' in l for l in rows)
   print('CONTINUED',w,flush=True)
  finally:n.step(w,'quit')
 else:
  term={"moss":"fire-moss","flame":"campfire"}.get(term,term)
  trial(w,term)
  b='before-'+('moss' if term=='fire-moss' else 'flame')
  assert saved(w+'-lit')==saved(b+'-lit')
  assert saved(w+'-out')==saved(b+'-out')
  assert 'You extinguish the wickrush candle.' in state(w)
  t=(r/(w+'.log')).read_text()
  assert not 'You extinguish the torch.' in t
  assert 'light the wickrush candle' in next(l for l in t.splitlines() if l.startswith('LIGHTLOG')),t[-452:]
 print('PASS',w,flush=True)
if __name__=='__main__':main(*args[1:4])
