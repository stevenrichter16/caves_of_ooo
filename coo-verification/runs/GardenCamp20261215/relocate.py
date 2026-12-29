from verifygarden import *
def move(w,src):
 start(w,src)
 try:
  rows=manage(w,'D','parked');n.pick(w,rows,'move');n.step(w,'rep 2 A;tap Escape;wait 0.2')
  back(w);save(w,'cancel');garden(w+'-cancel',7590,(35,12))
  moveto(w,'D','A','west');garden(w+'-west',7600,(33,12))
  rows=look(w,'D','reopened');assert 'On the ground: prepared planting bed' in rows and 'plant a seed' in '|'.join(rows)
  n.pick(w,rows,'plant a seed here');n.pick(w,snap(w,'seeds'),'sumpsieve');back(w);save(w,'seed');garden(w+'-seed',7610,(33,12),True,False)
  rows=manage(w,'A','return');n.pick(w,rows,'move');n.step(w,'rep 2 D;tap Enter;wait 0.26')
  log(w);assert state(w).startswith('input=AwaitingDirection');back(w);save(w,'blocked');garden(w+'-blocked',7610,(33,12),True,False)
 finally:n.step(w,'quit')
if __name__=='__main__':move('relocate','before-set')
