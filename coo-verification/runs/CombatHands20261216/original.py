from proof import *
def play(w,case):
 src='../CombatGear20261216/proof-'+case+'-save'
 with session(w,src):
  a=act(w,'wait .15','arrive')
  assert 'at=62,16 tick=497 hp=40' in a and 'marlback scrabbler at 63,16 HP 9/15' in a
  a=act(w,'tap I;wait .28','equipment')
  print([l for l in a.splitlines() if 'slots:' in l],flush=True)
  a=act(w,'tap Escape;wait .37;tap Numpad6;wait .43','first')
  print(brief(a)[-6:],flush=True)
  if mode(a)=='Normal':log(w)
if __name__=='__main__':play(*sys.argv[1:])
