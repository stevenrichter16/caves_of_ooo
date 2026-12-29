from meal import *
cart='../BurningCartCooking20261127/archives/'
lit=cart+'LitBeforeCook'
cold=cart+'AtCart'
hearth='../SillHearthField20261127/archives/LitOwnedHearth'
def singlerun(w,src,food,output):
 before=check(src);start(w,src)
 try:
  rows=look(w,'D','overview')
  if 'overturned cart' in rows:
   n.pick(w,rows,'overturned cart');rows=n.snap(w,'target');print('cart',rows,flush=True)
  if not food:
   assert not any(t.lower().startswith('cook ') for t in rows),rows
   game(w);n.archive(w,w+'-back');assert before==check(w+'-back')
  else:
   label='cook ['+food+' x1]'
   assert label in rows and 'cook >>' not in rows,rows
   capture(w,'meal')
   n.pick(w,rows,label);watch(w);game(w);n.archive(w,w+'-done');after=check(w+'-done')
   assert after[0]==before[0]+10 and any(bp==output and ct==1 for _,bp,ct in after[2]),after
 finally:n.step(w,'quit')
if __name__=='__main__':
 singlerun('still-cold',cold,None,None)
 singlerun('now-burning',lit,'raw meat','CookedMeat')
 singlerun('hearth-cook',hearth,'emberwheat sheaf','ToastedEmberwheat')
