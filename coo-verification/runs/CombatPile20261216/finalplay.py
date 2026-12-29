from rangeplay import *
def verify_line(w,role):
 st=(r/w/'fired.txt').read_text()
 if role=='miss': assert 'Your Arc Bolt dissipates harmlessly.' in messages(st)
 elif role=='frog':assert any('Your Arc Bolt jolts reedfrog for ' in s for s in messages(st))
 elif role=='pool':assert any('Your Arc Bolt jolts mire' in s for s in messages(st)) and 'mire is electrified!' in messages(st)
 for suffix in ['-paid','-kept']:
  a=read(r/(w+suffix));f=a['field_ref']
  print(w,suffix,[(i,bp,a['cells'].get(k),[t for t in ('ElectrifiedEffect','StunnedEffect') if t.encode() in body]) for k,(i,bp,body) in a['entries'].items() if bp in ['Reedfrog','MirePool'] and a['cells'].get(k) and (bp=='Reedfrog' or a['cells'][k]==(71,6))][:5],flush=True)
def pointer(w):
 start(w,'marsh-out')
 try:
  before=state(w)
  s=now(w,'arc-click','mouse')
  if 'input=AwaitingDirection' not in s:
   print('Pointer did not select a slot.',flush=True);return
  assert brief(before)==brief(s) and 'Arc Bolt - press a direction to cast.' in messages(s)
  back=now(w,'tap Escape','cancel');assert brief(back)==brief(s) and 'input=Normal' in back
  print('POINTER PASS',flush=True)
 finally:n.step(w,'quit')
def run(w):
 shotAt(w+'-six','gap-p1','tap Digit4','tap Numpad1','tap Escape')
 verify_line(w+'-six','miss')
 shotAt(w+'-five','gap-p2','tap Digit4','tap Numpad1')
 verify_line(w+'-five','frog')
 shotAt(w+'-pool',seed,'pad West;wait 0.33;padpoint -1 1','padstep -1 1','pad East')
 verify_line(w+'-pool','pool')
 pointer(w+'-mouse')
 print('DONE',flush=True)
if __name__=='__main__':run('release')
