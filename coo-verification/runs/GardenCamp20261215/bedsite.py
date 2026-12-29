from lift import *
def park(w,src):
 start(w,src)
 try:
  checkpack(w,'camp still')
  directions=itemopts(w)
  print('choices',directions,flush=True)
  if any('south' in k and 'southw' not in k and 'southe' not in k for k in directions):
   choice=next(k for k in directions if 'south' in k and 'southw' not in k and 'southe' not in k)
   choose(w,choice);n.step(w,'tap Enter;wait 0.3');log(w);back(w);save(w,'set')
   rows=look(w,'S','still')
   for txt in ['use a carried item','plant a seed','sumpsieve seed']:
    if any(txt in k for k in rows):
     n.pick(w,rows,txt);rows=snap(w,txt.split(' ')[0])
   log(w);back(w);save(w,'after')
 finally:n.step(w,'quit')
if __name__=='__main__':park('under','lift-tilled')
