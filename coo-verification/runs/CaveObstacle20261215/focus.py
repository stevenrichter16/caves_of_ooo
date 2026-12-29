from gather import *
def run(w,src,verb):
 start(w,src)
 try:
  before=obs(src)
  rows=n.cm(w,'Period','reopened')
  i=next(i for i,s in enumerate(rows) if s.startswith(verb+' '))
  down=sum(bool(re.fullmatch('[a-z]',s)) for s in rows[:i])-1
  n.step(w,'rep '+str(down)+' Down;wait 0.3')
  kept=shot(w,verb+'-selected')
  print(kept[-330:],flush=True)
  game(w);assert saveobs(w,'back')==before
  print('PASS',w)
 finally:n.step(w,'quit')
run('pool-detail','rock-foot-earned','skim')
run('cold-detail','rock-rime-earned','shave')
