from landplay import *
base='../SillCivilianAid20261128/archives/SillCalmEarnedBaseline'
def see(w):
 with session(w,base) as j:
  a=state(w);(r/w/'before.txt').write_text(a)
  assert 'at=37,9 tick=2260 hp=40' in a and 'Kesset Lowbank, scribe at 37,8 HP 13/20' in a,a[:200]
  b=act(w,'tap C;wait .16;tap Numpad8;wait .36','offer')
  capture(w,'offer')
  print((r/w/'offer.labels.txt').read_text()[:560],flush=True)
  assert 'treat with healing tonic' in b and snapshots(a)==snapshots(b)
  c=act(w,'tap F1;wait .38','details')
  capture(w,'details')
  print((r/w/'details.labels.txt').read_text()[:445],flush=True)
  assert snapshots(a)==snapshots(c)
  e=act(w,'tap Escape;wait .4','back')
  if mode(e)!='Normal':e=act(w,'tap Escape','exit')
  assert mode(e)=='Normal' and snapshots(a)==snapshots(e)
if __name__=='__main__':see(sys.argv[1])
