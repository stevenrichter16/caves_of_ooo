from hollow import *
def bank(w,save=src):
 start(w,save)
 try:
  watch(w)
  for direction,name in [('W','north'),('S','south'),('A','west'),('Numpad9','ne')]:
   z=look(w,direction,name)
   if name=='north':capture(w,'north-menu')
   if name in ('north','south') and any('examine' in t.lower() for t in z):
    n.pick(w,z,'examine');print('read',n.snap(w,name+'-examine')[:26],flush=True)
   game(w)
  pack(w);print('items',inventory_rows(w),flush=True)
  select(w,'hatchet');print('tool',itemopts(w),flush=True)
  game(w);watch(w)
 finally:n.step(w,'quit')
if __name__=='__main__':bank('stems')
