from devices import *
w='recover'
start(w,'overlap-laid')
try:
 goods('overlap-laid');rows=look(w,'S','camp')
 n.step(w,'rep 12 Down;wait 0.25');tail=n.snap(w,'tail')
 print('PAGE',tail[-13:],flush=True)
 if any('everything here' in e.lower() for e in tail):
  n.pick(w,tail,'everything here');pile=n.snap(w,'pile');print('PILE',pile,flush=True)
  if any('hush strip' in v.lower() for v in pile):
   n.pick(w,pile,'hush strip');rows=n.snap(w,'strip');print('STRIP',rows,flush=True)
   if any('take up the hush' in v.lower() for v in rows):
    n.pick(w,rows,'take up the hush');watch(w)
  game(w);n.archive(w,w+'-after');goods(w+'-after')
finally:n.step(w,'quit')
