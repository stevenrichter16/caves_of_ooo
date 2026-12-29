from controlled import *
def road(w):
 with entered(w,'../CombatTruce20261216/old-working'):
  s=readout(w,'tent')
  assert 'sworn=True' in s and 'state=Working' in s
  n.step(w,'rep 2 D;rep 3 Numpad3;rep 5 S;rep 1 Numpad1;rep 3 A;rep 1 Numpad1;wait .7')
  assert '2699@18,23' in readout(w,'edge')
  n.step(w,'rep 2 S;wait 1.6')
  s=readguest(w,'welcome',True)
  capture(w,'notice')
  print('welcome',state(w)[:82],flush=True)
  assert 'count=3' in s and 'active=7580' in s
  clear(w)
  mark(w,'focus','tap L;rep 2 Numpad1')
  clear(w)
  n.archive(w,w+'-oath')
  n.step(w,'tap W;wait .8')
  readout(w,'left')
  n.step(w,'tap S;wait .8')
  clear(w)
  s=readguest(w,'back',True)
  assert s.count('count=3')==1 and 'active=7580' in s and 'money=0' in s
  n.archive(w,w+'-return')
if __name__=='__main__':road(sys.argv[1])
