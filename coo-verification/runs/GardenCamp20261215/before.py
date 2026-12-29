from lift import *
earned='torch-after-torch'
def put(w,di,name):
 rows=look(w,di,name);n.pick(w,rows,'set down');log(w);back(w)
def prev(w):
 start(w,earned)
 try:
  put(w,'D','east-ground');save(w,'set');rows=look(w,'D','covered')
  n.pick(w,rows,'use a carried item');rows=snap(w,'available')
  assert 'plant a seed here' in '|'.join(rows);back(w)
  checkpack(w,'sumpsieve seed');choose(w,'to the east');n.step(w,'tap Enter;wait 0.32');log(w);back(w);save(w,'overlap')
 finally:n.step(w,'quit')
if __name__=='__main__':prev('before')
