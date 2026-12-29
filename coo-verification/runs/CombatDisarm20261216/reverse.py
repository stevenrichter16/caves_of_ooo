from proof import *
from outfit import mark
def right_only(w):
 with session(w,'../CombatGear20261216/proof-auto-save'):
  v=mark(w,'hands','tap I;wait .4;tap Down')
  assert 'inventory pane=0 equip=4' in v,v[-320:]
  q=mark(w,'taken','tap E;wait .34')
  print([l for l in q.splitlines() if l.startswith('slots:')],flush=True)
  pair.game(w);v=state(w);assert mode(v)=='Normal'
  assert 'tick=497' in v and 'hatchet' in packline(v) and 'dagger' not in packline(v)
  n.archive(w,w+'-save')
  z=act(w,'tap Numpad6;wait .48','first')
  print(brief(z)[-7:],flush=True)
  if mode(z)=='Normal':log(w)
if __name__=='__main__':right_only(sys.argv[1])
