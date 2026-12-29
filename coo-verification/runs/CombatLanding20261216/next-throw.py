from target import *
with session('next-hand',near) as w:
 a=state(w);assert tick(a)==3610
 s,words=panel(w,'padmod RightShoulder','hand')
 print(s.splitlines()[0],location(s),flush=True)
 if s.startswith('input=ControllerMenu'):
  n.step(w,'pad East;wait .4')
  b=state(w)
  assert b.startswith('input=Normal') and location(a)==location(b)
  print('B',location(b),flush=True)
  (r/w/'cancel.txt').write_text(b)
