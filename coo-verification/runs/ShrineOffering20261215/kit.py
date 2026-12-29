from traytest import *
from devices import *
legacy='../DeviceGround20261215/tray-check-built'
def box(w,src):
 start(w,src)
 try:
  tiles(src);pack(w);select(w,'settling tray');print('PACK',itemopts(w),flush=True);game(w)
  for k,v in [('Numpad3','se'),('Numpad9','ne'),('A','west'),('D','east')]:
   rows=look(w,k,v);game(w)
  n.archive(w,w+'-cancel');tiles(w+'-cancel')
 finally:n.step(w,'quit')
if __name__=='__main__':box('base',outside)
