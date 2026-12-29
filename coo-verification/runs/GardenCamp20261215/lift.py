from walkkit import *
from packbed import *
def lift(w,di):
 rows=manage(w,di,'pickup');n.pick(w,rows,'take up');log(w);back(w)
def checkpack(w,term):
 pack(w);print('pack',inventory_rows(w)[-28:],flush=True);select(w,term);print(term,itemopts(w),flush=True)
def till(w,di):
 rows=look(w,di,'prepare');n.pick(w,rows,'Till soil');log(w);back(w)
def tent(w):
 start(w,s)
 try:
  lift(w,'A');till(w,'S');save(w,'tilled')
  checkpack(w,'camp still');back(w)
 finally:n.step(w,'quit')
if __name__=='__main__':tent('lift')
