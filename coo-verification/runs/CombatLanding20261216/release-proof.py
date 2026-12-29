from waits import *
def blocked():
 with session('now-checked-danger',hot) as w:
  a=state(w)
  start=tick(a)
  b=do(w,waitkey,'opened')
  capture(w,'danger')
  rows=(r/w/'danger.labels.txt').read_text()
  assert 'Wait one turn' in rows and 'Wait 10 turns (Blocked - enemy in sight)' in rows and 'Wait 100 turns (Blocked - enemy in sight)' in rows, rows
  c=do(w,'pad East','dismissed')
  assert c.startswith('input=Normal') and tick(c)==start
  for tag,cmd in [('ten','pad DpadDown'),('hundred','pad DpadDown;pad DpadDown')]:
   s=do(w,waitkey+';'+cmd+';pad South',tag,tag=='ten')
   assert s.startswith('input=Normal') and location(s)==location(a) and brief(s)[-1]=='Enemy in sight. Wait one turn at a time.'
  for tag,cmd in [('explore','padmod North'),('point','pad LeftStick')]:
   s=do(w,cmd,tag)
   assert s.startswith('input=Normal') and location(s)==location(a) and brief(s)[-1]=='Enemy in sight. Move one step at a time.'
  n.archive(w,'now-declined')
 with session('now-restored-danger','now-declined') as w:
  assert location(state(w))==location(a)
  s=do(w,waitkey+';pad South;wait .44','one', True)
  assert tick(s)==start+10
  n.archive(w,'now-intentional')
 with session('now-restored-one','now-intentional') as w:
  assert location(state(w))==location(s)
  print('continued',location(state(w)),brief(state(w))[-3:],flush=True)
def safe():
 with session('now-checked-calm',quiet) as w:
  a=state(w);start=tick(a)
  b=do(w,waitkey,'safe')
  assert 'Wait 10 turns (stops for danger)' in b and 'Wait 100 turns (stops for danger)' in b
  s=do(w,'pad DpadDown;pad South;wait 2.8','ten',True)
  assert tick(s)==start+100 and brief(s)[-1]=='You finish waiting.',(tick(s),brief(s)[-2:])
  t=do(w,waitkey+';pad DpadDown;pad DpadDown;pad South;wait .16;pad East;wait .27','stop',True)
  z=do(w,'wait .59','held')
  assert tick(s)<tick(t)<tick(s)+1000 and tick(z)==tick(t)
  assert brief(t)[-1]=='You stop.' and brief(z)[-1]=='You stop.'
  fresh=do(w,'pad East','again')
  assert brief(fresh)[-1]=='You are already fully healed.' and tick(fresh)==tick(z)
  for command,name in [('tap Period','keyboard'),('padstep 1 0','move')]:
   event=do(w,waitkey+';pad DpadDown;pad DpadDown;pad South;wait .12;'+command+';wait .28',name)
   assert brief(event)[-1]=='You stop.' and 'at=40,24' in location(event) and tick(z)<tick(event)<tick(z)+1000
   z=do(w,'wait .33',name+'-held')
   assert location(z)==location(event)
  n.archive(w,'now-quiet-saved')
 with session('now-restored-quiet','now-quiet-saved') as w:
  a=do(w,'wait .48','after')
  assert tick(a)==tick(z)
if __name__=='__main__':
 for arg in sys.argv[1:]:globals()[arg]()
