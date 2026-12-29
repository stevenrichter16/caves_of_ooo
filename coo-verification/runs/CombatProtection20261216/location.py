from proof import *
from outfit import mark
from variant import labels
import sys
seed='../CombatGear20261216/proof-pack-save'
def details(w):
 with session(w,seed):
  a=obs(w,'supply-hand Buckler;wait .18','bare')
  print(line(w,'bare'),flush=True)
  b=mark(w,'stock','tap I;wait .32;tap Space;wait .23;tap Down;wait .19;tap Down')
  print(labels(w,'stock'),flush=True)
  c=mark(w,'read','tap F1')
  print(labels(w,'read')[:1300],flush=True)
  pair.game(w)
  z=obs(w,'wait .12','back')
  assert mode(z)=='Normal'
  commit(w,'back',z)
if __name__=='__main__':details(sys.argv[1])
