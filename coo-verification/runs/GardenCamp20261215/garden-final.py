from relocate import *
def change(w):
 start(w,'transplant-south')
 try:
  covered=look(w,'S','first')
  assert 'move to bed (35, 12)' not in '|'.join(covered) and 'sumpsieve' in covered[0]
  back(w);lift(w,'D');save(w,'free');garden(w+'-free',7610,None,False,False)
  rows=look(w,'S','can-move')
  assert 'move to bed (35, 12)' in '|'.join(rows)
  capture(w,'transplant-after-lifting')
  n.pick(w,rows,'move to bed (35, 12)');log(w);back(w);save(w,'done')
  assert garden(w+'-done',7620,None,True,False)==['23330']
 finally:n.step(w,'quit')
def keep(w,src):
 start(w,src)
 try:
  rows=look(w,'D','sprout');back(w);assert 'sumpsieve' in rows[0]
  save(w,'continued');assert garden(w+'-continued',7620,None,True,False)==['23330']
 finally:n.step(w,'quit')
if __name__=='__main__':
 change('liftfirst');keep('kept','liftfirst-done')
 bedtest('site');returntest('sow','site-park');home('home','sow-west');old('recover');move('shift','before-set')
