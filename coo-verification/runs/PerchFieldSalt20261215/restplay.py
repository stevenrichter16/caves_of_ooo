from bedside import *
def visit(w,src,dir,command,tick,advance,expect):
 start(w,src)
 try:
  prior=checkpoint(src);assert prior[0]==tick
  rows=look(w,dir,'options');capture(w,'choice')
  assert all(any(t in row for row in rows) for t in expect),rows
  game(w);n.archive(w,w+'-back')
  assert checkpoint(w+'-back')==prior
  rows=look(w,dir,'action');n.pick(w,rows,command);watch(w);game(w);capture(w,'awake')
  n.archive(w,w+'-woke');v=checkpoint(w+'-woke')
  if v[0]==tick:
   print('REFUSAL',state(w)[-430:],flush=True)
  else:
   assert v[0]==tick+advance and v[1:3]==prior[1:3],v
   rows=look(w,dir,'after');capture(w,'after-read');game(w)
 finally:n.step(w,'quit')
def recheck(w,src,dir):
 start(w,src)
 try:
  base=checkpoint(src)
  rows=look(w,dir,'returning');capture(w,'again')
  game(w);n.archive(w,w+'-verified');assert checkpoint(w+'-verified')==base
 finally:n.step(w,'quit')
def firevisit(w):
 start(w,edge)
 try:
  n.walk(w,edge,18,19,w+'-between');before=checkpoint(w+'-between')
  f=look(w,'A','permanent');capture(w,'fire');game(w)
  b=look(w,'D','beside');capture(w,'step');game(w)
  assert 'Step onto' in ' '.join(b)
  n.archive(w,w+'-read');assert checkpoint(w+'-read')==before
 finally:n.step(w,'quit')
if __name__=='__main__':
 p='baseline-point'
 bed=['sleep (about 1 hour)','sleep until Height (about 4 hours)']
 fire=['rest (about 1 hour)','rest until Dusk (3 hours)']
 visit('sleep',p,'Period','sleep (',3710,60,bed)
 visit('rise',p,'Period','sleep until',3710,190,bed)
 recheck('awake','rise-woke','Period')
 firevisit('between')
 visit('quick',sumphold,'Numpad9','rest (',8820,60,fire)
 visit('dusk',sumphold,'Numpad9','rest until',8820,180,fire)
 recheck('later','dusk-woke','Numpad9')
