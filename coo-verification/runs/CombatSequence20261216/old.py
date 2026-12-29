from verifyticks import *
from pathlib import Path
seed='../CombatDefeat20261216/defeat-traveler-copy'
def show(s):
 print(' '.join(s.splitlines()[:3]),flush=True)
 print(' / '.join(messages(s)[-6:])[:465],flush=True)
 print(next((x[:126] for x in s.splitlines() if x.startswith('UI GameplayHotbarLedger')),''),flush=True)
if __name__=='__main__':
 w='before';start(w,seed)
 try:
  for k,t in [('tap Digit4','prompt'),('tap Escape','cancel'),('tap Digit4;wait 0.18;tap D;wait 0.57','empty')]:
   s=shot(w,k,t);show(s)
 finally:n.step(w,'quit')
