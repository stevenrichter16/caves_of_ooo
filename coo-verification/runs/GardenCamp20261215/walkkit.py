from fieldbed import *
def manage(w,di,tag):
 rows=look(w,di,tag+'-still')
 n.pick(w,rows,'manage still');return snap(w,tag+'-choices')
def moveto(w,di,to,tag):
 rows=manage(w,di,tag);n.pick(w,rows,'move');log(w)
 print(state(w)[:200],flush=True)
 n.step(w,'rep 2 '+to+';tap Enter;wait 0.4');log(w);back(w);return save(w,tag)
def under(w):
 start(w,s)
 try:
  a=moveto(w,'A','D','park')
  rows=look(w,'D','atbed')
  if 'everything here' in '|'.join(rows):
   n.pick(w,rows,'everything here');rows=snap(w,'options')
  if 'plant a seed' in '|'.join(rows):
   n.pick(w,rows,'plant a seed');rows=snap(w,'seed');n.pick(w,rows,'sumpsieve');log(w)
  back(w);save(w,'after')
 finally:n.step(w,'quit')
if __name__=='__main__':under('move')
