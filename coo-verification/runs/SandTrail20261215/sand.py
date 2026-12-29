from air import *
torch='../CampGarden20261213/overflow-kept'
floor='../CampGarden20261213/recovered-harvest'
ice='../NaturalIceApproach20261201/at-ice-edge'
def menu(w):
 pack(w);select(w,'silver sand');print(w,itemopts(w),flush=True)
def check(w,src):
 start(w,src)
 try:
  print(state(w)[:281]);menu(w);capturetext(w,'underfoot');game(w)
  if src==torch:
   n.step(w,'tap S;wait 0.3');print(state(w)[:250]);menu(w);capturetext(w,'walked');game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 check('on-torch',torch);check('on-grass',floor);check('near-ice',ice)
