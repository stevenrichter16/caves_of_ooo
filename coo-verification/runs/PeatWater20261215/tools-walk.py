from equipped import *
def walk(w,src):
 start(w,src)
 try:
  for tag in ['hand bellows','watering grimoire']:
   pack(w);select(w,tag);print('drop',tag,itemopts(w),flush=True);paidkeys(w,'drop');game(w);watch(w)
  arch(w,'light');rows=n.cm(w,'Numpad1','seam');print('seam',rows[:16],flush=True)
  n.pick(w,rows,'gather loose');game(w);watch(w);a=arch(w,'gathered')
  if not any(bp=='RainClaySpoil' and loc=='pack' for _,bp,_,loc,_ in a[3]):return
  inspect(w,'rain-loosened','wet');inspect(w,'hand sieve','sieve')
  pack(w);select(w,'rain-loosened');paidkeys(w,'examine');print('ex',capturetext(w,'detail')[-710:],flush=True);game(w)
  pack(w);select(w,'rain-loosened');paidkeys(w,'drop');game(w);arch(w,'dropped')
  n.step(w,'rep 4 Period;wait 0.24');arch(w,'waited');watch(w)
 finally:n.step(w,'quit')
if __name__=='__main__': walk('lighter','early-here')
