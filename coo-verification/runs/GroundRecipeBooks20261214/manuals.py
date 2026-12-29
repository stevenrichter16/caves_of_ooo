from browse import *
def inspect(w,src,item,grant=False):
 start(w,src)
 try:
  if grant:
   d=approach(w,'10009');q=n.chat(w,d,'elder');q=n.choose(w,q,'records about repairing','manual');q=n.choose(w,q,"I'll take it.",'received');game(w);n.archive(w,'well-manual-given')
  pack(w);select(w,item);rows=n.snap(w,'manual-in-pack');print(w,'ACTIONS',rows[-15:],flush=True)
  n.cmd(r/'play.py','pick',w,'examine');print('EXAMINE',n.snap(w,'manual-reader')[-40:],flush=True)
 finally:n.step(w,'quit')
inspect('prior-oven-guide','../SillOvenRepair20261213/origin',"oven builder")
inspect('prior-well-manual','paper-given','well maintenance manual',True)
