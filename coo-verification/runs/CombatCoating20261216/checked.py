from target import *
def heard(s):return sorted([l for l in watch(s) if l.startswith('actor: ')])
def checked():
 a,q,h=branch('pointed','paddirected 1 -1 LeftShoulder aim',shot=True,save=True)
 assert '60,10' in q and '60,10 hp=14' in h[0] and tick(a)==3620
 with session('restored','pointed-saved') as w:
  b=state(w)
  print(w,location(b),watch(b),flush=True)
  (r/w/'final.txt').write_text(b)
  capture_scene(w,'continued')
  assert location(a)==location(b) and heard(a)==heard(b)
 compare()
def compare():
 for name,cmd,wanted in [
 ('south','paddirected 0 -1 LeftShoulder aim','59,10 hp=4'),
 ('free','pad LeftShoulder','59,10 hp=4'),
 ('key','tap Numpad3','60,10 hp=14'),
 ('step','padstep 1 -1','60,10 hp=14'),
 ('released','paddirected 1 -1 LeftShoulder aim release;pad LeftShoulder','59,10 hp=4'),
 ('empty','paddirected 0 1 LeftShoulder aim',None),
 ('cancel','padmod LeftShoulder;pad East',None),
 ('deliberate','padmod LeftShoulder;wait .2;tap Numpad3','60,10 hp=14')]:
  s,q,h=branch(name,cmd,shot=name=='empty')
  if wanted:assert h and wanted in h[0] and tick(s)==3620, name
  else:
   assert not h and tick(s)==3610 and s.startswith('input=Normal'), name
   if name=='empty':assert 'No visible enemy there.' in brief(s)[-1]
 neutral()
def neutral():
 s,q,h=branch('protected','paddirected 0 -1 LeftShoulder aim',at_yard+'next-adjacent',shot=True)
 assert '39,19' in q and not h and tick(s)==70 and 'No visible enemy there.' in brief(s)[-1]
