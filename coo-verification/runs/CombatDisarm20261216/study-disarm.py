from proof import *
def study(w):
 with session(w,'../CombatGear20261216/proof-pack-save'):
  v=obs(w,'supply-hand Cudgel 0;points;wait .18','before')
  assert 'sp=2 ' in line(w,'before')
  a=act(w,'tap X;wait .25;rep 5 E;wait .29','shop')
  capture(w,'book')
  assert '> Cudgel' in (r/w/'book.labels.txt').read_text()
  z=act(w,'tap Enter;wait .19;tap Right;tap Enter;wait .32;rep 10 Down;wait .33','select')
  capture(w,'pick')
  assert '> Disarm' in (r/w/'pick.labels.txt').read_text()
  b=obs(w,'tap Enter;wait .21;tap Right;tap Enter;wait .31','learn')
  capture(w,'learned')
  q=obs(w,'tap Escape;wait .24','ready')
  assert mode(q)=='Normal' and 'sp=0 cd=0' in line(w,'ready')
  commit(w,'ready',q)
if __name__=='__main__':study(sys.argv[1])
