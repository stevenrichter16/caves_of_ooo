from chase import *
def sound(w,repeat):
 with session(w,'../CombatGear20261216/proof-cancel-save') as j:
  init=state(j)
  u=act(j,'hear;wait .35;tap Period;wait .63;check-pursuit','still',True)
  show('still',u)
  z=act(j,'tap Numpad7;wait .74;check-pursuit','step',True)
  show('step',z)
  print((r/j/'after.txt').read_text(),[t for t in brief(z) if 'hear' in t],flush=True)
  n.archive(w,w+'-save')
 if repeat:
  with session(w+'-again',w+'-save') as k:
   b=act(k,'check-pursuit','continued')
   print((r/k/'after.txt').read_text(),flush=True)
   assert snapshots(z)==snapshots(b)
   n.archive(k,w+'-resaved')
  assert check(w+'-save')==check(w+'-resaved')
if __name__=='__main__':sound(sys.argv[1],len(sys.argv)>2)
