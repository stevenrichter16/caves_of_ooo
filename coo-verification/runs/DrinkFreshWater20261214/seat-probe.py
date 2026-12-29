from browse import *
w='sit-and-step-away';start(w,'../PackedLoanReturns20261214/bought-satchel')
try:
 d=approach(w,'52175');rows=n.cm(w,d,'chair-from-beside');print('beside',d,rows,flush=True)
 if 'sit in chair' not in rows:
  print('other on cell',rows,flush=True)
 else:
  n.pick(w,rows,'sit in chair');game(w);log(w)
  n.step(w,'tap '+d+';wait 0.22');log(w)
  rows=n.cm(w,'Period','chair-underfoot');print('on the square',rows,flush=True)
  if 'sit in chair' not in rows and any('everything here' in x for x in rows):
   n.pick(w,rows,'everything here');rows=n.snap(w,'pile');n.pick(w,rows,'chair');rows=n.snap(w,'chair')
  if 'sit in chair' in rows:
   n.pick(w,rows,'sit in chair');game(w);log(w)
   t=state(w)
   if 'effects=SittingEffect' in t or 'SittingEffect' in t.splitlines()[2]:
    capture(w,'sitting');n.step(w,'tap A;wait 0.22');log(w);n.archive(w,'after-chair-input')
finally:n.step(w,'quit')
