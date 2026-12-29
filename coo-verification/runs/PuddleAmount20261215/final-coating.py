from walkforage import *
root='../WildHarvest20261215/field-comb-taken'
def inspectcoat(archive,tick,coated,owned=0):
 t=cmpwild(archive,'2117','Honeycomb')
 a=read(r/archive)
 print('hp',a['metadata']['HPSummary'],'coat',b'LiquidCoveredEffect' in a['player'],flush=True)
 assert t[0]==tick and not t[2] and sum(q for i,q,o in t[3] if o)==owned
 assert (b'LiquidCoveredEffect' in a['player'])==coated
def history(w,name):
 n.step(w,'tap F2;wait 0.29')
 text=capturetext(w,name);print('world log',text[-650:],flush=True)
 game(w)
 return text
def coat(w):
 start(w,root)
 try:
  inspectcoat(root,4300,False,1)
  pack(w);select(w,'honeycomb');print(itemopts(w),flush=True)
  choose(w,'smear sticky');capture(w,'choice');game(w)
  n.archive(w,w+'-cancel');inspectcoat(w+'-cancel',4300,False,1)
  pack(w);select(w,'honeycomb');n.cmd(r/'play.py','pick',w,'smear sticky coating')
  watch(w);game(w)
  st=state(w)
  assert st.count('You coat yourself in honey.')==1 and 'onto the creature' not in st and 'honey-covered.' not in st and 'effects=LiquidCoveredEffect' in st
  history(w,'applied')
  n.archive(w,w+'-paid');inspectcoat(w+'-paid',4310,True)
 finally:n.step(w,'quit')
def resume(w,src):
 start(w,src)
 try:
  watch(w)
  assert 'effects=LiquidCoveredEffect' in state(w)
  n.archive(w,w+'-kept');inspectcoat(w+'-kept',4310,True)
  for j in range(5):
   n.step(w,'tap Period;wait 0.25');watch(w)
   if 'effects=LiquidCoveredEffect' not in state(w):break
  assert state(w).count('You are no longer coated in honey.')==1
  history(w,'cleared');n.archive(w,w+'-dry');inspectcoat(w+'-dry',4320+10*j,False)
 finally:n.step(w,'quit')
if __name__=='__main__':
 coat('final-spread')
 resume('final-sticky','final-spread-paid')
