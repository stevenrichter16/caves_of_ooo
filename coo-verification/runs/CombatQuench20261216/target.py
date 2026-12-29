from next import *
def contacts(w):
 p=r/w/'contacts.txt'
 return p.read_text().splitlines() if p.exists() else []
def branch(w,cmd,initial=near,shot=False,save=False):
 with session(w,initial) as w:
  a=state(w);print('start',w,location(a),watch(a)[:3],flush=True)
  n.step(w,'watch;'+cmd+';wait .51')
  s=state(w);p=r/w/'aim.txt';q=p.read_text().strip() if p.exists() else ''
  hits=contacts(w)
  print(w,q,location(s),hits[:3],brief(s)[-2:],flush=True)
  (r/w/'final.txt').write_text(s)
  if shot:capture_scene(w,'exchange')
  if save:n.archive(w,w+'-saved')
  return s,q,hits
def before():
 a,aim,hits=branch('old-diagonal','paddirected 1 -1 LeftShoulder aim',shot=True)
 assert '60,10' in aim and hits and '59,10 hp=4' in hits[0], (aim,hits)
 for name,cmd in [('step','tap Numpad3'),('free','pad LeftShoulder'),('release','paddirected 1 -1 LeftShoulder aim release')]:
  b,q,h=branch('old-'+name,cmd)
  if name=='release': assert not h and tick(b)==3610
  else: assert ('60,10 hp=14' if name=='step' else '59,10 hp=4') in h[0]
if __name__=='__main__':
 from checked import checked,compare,neutral
 for op in sys.argv[1:]:globals()[op]()
