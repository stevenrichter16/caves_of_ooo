from snack import *
from trailcheck import heat
if __name__=='__main__':
 meal_branch('field-stop-ready','camp-pantry')
 heat('meal','camp-pantry','brush kindling')
 cook('cooking','meal-lit')
 src='cooking-after';w='after-meal'
 start(w,src)
 try:
  before=sample(src);food=mealstock(src)
  look(w,'A','remains');capture(w,'flame')
  assert snap(w,'returned')==before and food==mealstock(w+'-returned')
 finally:n.step(w,'quit')
