from target import *
def location(s):return next(l for l in s.splitlines() if l.startswith('zone='))
with session('next-recheck',near) as w:
 a=state(w);assert tick(a)==3610
 n.step(w,'padmod RightShoulder;pad DpadDown;pad South;wait .41')
 b=state(w);print(b.splitlines()[0],location(b),brief(b)[-2:],flush=True)
 (r/w/'selected.txt').write_text(b)
 if b.startswith('input=ThrowTargeting'):
  n.step(w,'pad DpadDown;wait .22;pad DpadRight;wait .26')
  capture_scene(w,'selected-aim')
  s=state(w);print(s.splitlines()[0],location(s),brief(s)[-2:],flush=True)
  n.step(w,'pad East;wait .29')
  c=state(w);(r/w/'back.txt').write_text(c)
  print('Back',c.splitlines()[0],location(c),flush=True)
  assert location(c)==location(a) and watch(c)==watch(a)
  items=lambda v:next(x for x in v.splitlines() if x.startswith('pack:'))
  assert items(a)==items(c)
  print('Same pack, health and actors after B',flush=True)
