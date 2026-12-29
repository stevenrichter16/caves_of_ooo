from dew import *
def escape(w,save):
 start(w,save)
 try:
  watch(w);t=store(w,'initial')
  pack(w);select(w,'healing tonic');print('healing',itemopts(w),flush=True)
  n.cmd(r/'play.py','pick',w,next(x for x in itemopts(w) if any(k in x.lower() for k in ('apply','drink','quaff'))))
  watch(w);game(w);store(w,'tonic')
  n.step(w,'tap D;wait 0.28');watch(w);store(w,'out')
 finally:n.step(w,'quit')
if __name__=='__main__':escape('release','trapped-step3')
