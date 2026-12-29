from firstclue import *
from snack import mealstock
def aftermath(w,src):
 start(w,src)
 try:
  sample(src)
  rows=look(w,'A','camp')
  assert 'Fuel: 4 / 30' in rows and 'Flame remaining: about 8 turns' in rows
  game(w);rows=look(w,'Numpad7','cleared');assert 'gather kindling' not in rows
  snap(w,'back')
  assert mealstock(w+'-back')==mealstock(src) and sample(w+'-back')==sample(src)
 finally:n.step(w,'quit')
clue('cold-clue',edge,True)
aftermath('reader-check','cooking-after')
