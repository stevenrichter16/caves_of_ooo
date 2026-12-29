from plants import *
def act(w='in-pack',src=dry):
 start(w,src)
 try:
  water(w);choose(w,'water sumpsieve east');capture(w,'choice')
  n.step(w,'tap Enter;wait 0.42')
  log(w);game(w);capture(w,'watered')
  n.archive(w,w+'-paid'); result=observe(w+'-paid')
  assert result==observe('field-paid')==observe('old-one-after'),result
  rows=n.cm(w,'D','paid')
  print('after watering',rows)
  game(w)
  water(w)
  assert not any(t.startswith('water ') for t in itemopts(w))
  game(w)
 finally:n.step(w,'quit')
def after(w='field-return',src='in-pack-paid'):
 start(w,src)
 try:
  n.archive(w,w+'-continued')
  assert observe(w+'-continued')==observe(src)
  rows=n.cm(w,'D','continued');print('continued',rows,flush=True);n.pick(w,rows,'examine');capture(w,'reader')
  game(w)
  print(n.step(w,'tap S;wait 0.2;tap W;wait 0.2')[:205],flush=True)
  assert 'at=34,12 ' in state(w)
  n.step(w,'rep 5 Period;wait 0.3');log(w)
  n.archive(w,w+'-ripe')
  observe(w+'-ripe');rows=n.cm(w,'D','harvest')
  print('ripe',rows,flush=True)
  n.pick(w,rows,'harvest into your pack');log(w);game(w)
  n.archive(w,w+'-gathered');observe(w+'-gathered')
  capture(w,'produce')
 finally:n.step(w,'quit')
def from_c(w='from-bed'):
 start(w,dry)
 try:
  rows=n.cm(w,'D','bed');print('options',rows,flush=True)
  assert sum(x.startswith('water ') for x in rows)==1,rows
  n.pick(w,rows,'water with');log(w);game(w);n.archive(w,w+'-paid')
  assert observe(w+'-paid')==observe('field-paid')
 finally:n.step(w,'quit')
def review(w='check-pour'):
 pour(w,False);assert observe(w+'-after')==observe('old-both-after')
if __name__=='__main__':
 for t in [act,from_c,after,review]:
  try:t()
  except Exception:
   import traceback
   traceback.print_exc()
