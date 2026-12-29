from trapwalk import *
def carried(w,save='take-b-held'):
 start(w,save)
 try:
  info(save);pack(w);select(w,'mended fish trap');print('actions',itemopts(w),flush=True)
  capturetext(w,'carried')
  choose(w,'Examine');n.step(w,'tap Enter;wait 0.32');print(capturetext(w,'detail')[:600],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':carried('earlier')
