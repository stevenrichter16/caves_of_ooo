from seedbaseline import *
src='../GroundFilmChoices20261215/latest-frost-paid'
def check(w,p):
 start(w,p)
 try:
  base=checkpoint(p)
  rows=look(w,'W','path')
  assert any('ice (' in t for t in rows)
  capture(w,'ice');game(w);pack(w);select(w,'ember-fruit');print('fruit',itemopts(w));capture(w,'warm')
  game(w);n.archive(w,w+'-stop');assert checkpoint(w+'-stop')==base
  for i in range(3):
   n.step(w,'tap Period;wait 0.35');watch(w)
   look(w,'W','afterwait'+str(i));game(w)
  n.archive(w,w+'-wait');checkpoint(w+'-wait')
 finally:n.step(w,'quit')
if __name__=='__main__':check('fruit-start',src)
