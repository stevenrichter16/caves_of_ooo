from probe import *
def slim(s):
 print(s.splitlines()[0:2], ' | '.join(messages(s)[-4:])[:310],flush=True)
 print(next((x[:106] for x in s.splitlines() if x.startswith('UI GameplayHotbarLedger')),''),flush=True)
def frog(s):
 print(re.findall(r'reedfrog [0-9, ]+',s)[:1],flush=True)
def now(w,k,t,full=False):
 s=shot(w,k+(';' if k else '')+('wait 0.30' if full else 'wait 0.14'),t)
 slim(s);frog(s);return s
def prep(w):
 start(w,seed)
 try:
  now(w,'tap Digit4','prompt',True)
  now(w,'tap Escape','cancel')
  for j in range(1,5):
   st=now(w,'tap S;wait 0.32;tap Digit4','south'+str(j))
   if 'input=AwaitingDirection' not in st:break
   n.step(w,'tap Escape;wait 0.21')
   n.archive(w,w+'-step'+str(j))
 finally:n.step(w,'quit')
def shotAt(w,src,aim,commit,cancel=None):
 start(w,src)
 try:
  first=state(w);slim(first);frog(first)
  if cancel:
   line=now(w,aim,'initial')
   back=now(w,cancel,'cancel')
   assert 'input=AwaitingDirection' in line and 'input=Normal' in back
   assert brief(back)==brief(first)
   assert 'Cancelled.' in messages(back)
  s=now(w,aim,'choose',True)
  assert 'input=AwaitingDirection' in s and brief(first)==brief(s)
  fired=now(w,commit+';wait 0.76','fired',True)
  assert 'input=Normal' in fired and 'CD6' in fired
  n.archive(w,w+'-paid')
  before=proof(src);after=proof(w+'-paid')
  assert before[1]+10==after[1] and before[2]==after[2]
  assert before[-1]==after[-1]
 finally:n.step(w,'quit')
 c=w+'-again';start(c,w+'-paid')
 try:
  held=now(c,'','held')
  assert brief(held)==brief(fired) and 'CD6' in held
  refused=now(c,'tap Digit4','cooldown')
  assert 'cooldown' in messages(refused)[-1] and brief(refused)==brief(held)
  n.archive(c,w+'-kept');assert proof(w+'-kept')==after
  print('VERIFIED',w,flush=True)
 finally:n.step(c,'quit')
if __name__=='__main__':
 prep('delta')
 shotAt('frog','marsh-out','tap Digit4','tap D','tap Escape')
 shotAt('northwest',seed,'pad West','padstep -1 1','pad East')
