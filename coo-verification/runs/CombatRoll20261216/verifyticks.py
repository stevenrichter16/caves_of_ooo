from ticks import *
import re
def messages(st):
 return [t[5:] for t in st.splitlines() if t.startswith('log: ')]
def foe(w):
 src='low-foe-after1'
 start(w,src)
 try:
  old=state(w);report(old)
  assert 'HP 1/14' in old and 'tick=3720 hp=16' in old
  look=shot(w,'tap L;wait 0.23;tap W;wait 0.12;tap D','inspect')
  assert 'tick=3720 hp=16' in look
  game(w);assert brief(state(w))==brief(old)
  outcome=shot(w,'tap Period;wait 0.55','last-point');report(outcome)
  assert 'tick=3730 hp=16' in outcome and 'actor: sari-snake' not in outcome
  logs=messages(outcome)
  assert logs.count('sari-snake takes 1 bleed damage.')==1,logs
  assert logs.count('You gain 21 XP.')==1 and logs.count('sari-snake is killed by you!')==1,logs
  n.archive(w,w+'-paid')
  assert proof(src)[-1]==proof(w+'-paid')[-1]
 finally:n.step(w,'quit')
 cont=w+'-again'
 start(cont,w+'-paid')
 try:
  after=shot(cont,'','loaded');report(after)
  assert brief(after)==brief(outcome)
  assert messages(after).count('sari-snake takes 1 bleed damage.')==1
  n.archive(cont,w+'-kept');assert proof(w+'-kept')==proof(w+'-paid')
  later=shot(cont,'tap Period;wait 0.5','later');report(later)
  assert 'tick=3740 hp=16' in later and 'actor: sari-snake' not in later
  assert messages(later).count('You gain 21 XP.')<=1 and messages(later).count('sari-snake takes 1 bleed damage.')<=1
 finally:n.step(cont,'quit')
def selftest(w,src='../CombatRetreat20261216/diagonal-paid'):
 start(w,src)
 try:
  initial=state(w);report(initial)
  assert 'hp=6 ' in initial and 'AcidicEffect' in initial
  s=shot(w,'tap Period;wait 0.66','next');report(s)
  logs=messages(s);print('Readout',logs[-14:],flush=True)
  if 'hp=0 ' in s:
   after=[int(t) for t in re.findall(r'\((\d+) HP remaining\)', ' '.join(logs))]
   if after and after[-1]<4 and any('You take ' in l and 'acid damage.' in l for l in logs[-7:]):
    assert 'You take '+str(after[-1])+' acid damage.' in logs[-7:],logs
    n.step(w,'tap L;wait 1.5')
    back=shot(w,'','load-prior');report(back)
    assert brief(back)==brief(initial),(brief(initial),brief(back))
    return True
  return False
 finally:n.step(w,'quit')
if __name__=='__main__':
 foe('checked-foe')
 for i in range(4):
  if selftest('checked-self'+str(i)):break
 else:print('No matched lethal acid in four waits.')
