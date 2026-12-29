from verifyticks import *
def body(w,button):
 src='../CombatRetreat20261216/diagonal-paid'
 start(w,src)
 try:
  first=shot(w,'','before');report(first)
  assert 'hp=6 ' in first and 'at=54,17 tick=3710' in first and 'AcidicEffect' in first
  end=shot(w,'tap Period;wait 0.70','end')
  if 'hp=0 ' not in end:
   report(end);return 
  ls=messages(end)
  i=next(i for i in range(len(ls)-1,-1,-1) if ls[i].startswith('You are killed by'))
  print(w,button,ls[i-2:],flush=True)
  assert not any(t.startswith(('You can move again','You are no longer corroding','You stop bleeding','You are no longer poisoned')) for t in ls[i:])
  assert sum('You are dead.' in t for t in ls)==1
  acid=any('acid damage.' in t for t in ls[i:])
  if acid:assert ls[i]=='You are killed by acid corrosion!',ls
  got=shot(w,button+';wait 1.5','loaded')
  assert brief(got)==brief(first),(brief(got),brief(first))
  n.archive(w,w+'-back')
  assert proof(w+'-back')==proof(src)
  print('BACK',w,button,acid,flush=True)
  if not acid:return 'other'
  pack(w);select(w,'liquid flask');print('options',itemopts(w),flush=True)
  choose(w,'rinse acid');capture(w,'remedy')
  n.step(w,'tap Enter;wait 0.63');game(w)
  paid=shot(w,'','retried');report(paid)
  assert 'tick=3720' in paid and 'AcidicEffect' not in brief(paid)
  assert 'You rinse yourself. Corrosion stopped.' in paid
  assert 'You are no longer corroding.' in paid
  if 'hp=0 ' in paid:return 'lost'
  n.archive(w,w+'-rinsed')
  after=proof(w+'-rinsed')
  assert ('9873','LiquidFlask',1,9) in after[-1]
 finally:n.step(w,'quit')
 w2=w+'-again';start(w2,w+'-rinsed')
 try:
  kept=shot(w2,'','continued');report(kept)
  assert brief(kept)==brief(paid)
  n.archive(w2,w+'-kept')
  assert proof(w+'-kept')==after
  print('VERIFIED',w,button,brief(kept),flush=True)
  return 'lived'
 finally:n.step(w2,'quit')
def observed(w):
 src='../CombatDamage20261216/low-foe-after1'
 start(w,src)
 try:
  initial=state(w)
  assert 'HP 1/14' in initial
  end=shot(w,'tap Period;wait 0.60','release');report(end)
  ls=messages(end);print('Visible',ls,flush=True)
  assert 'You can move again.' in ls
  assert ls.count('sari-snake is killed by you!')==1 and ls.count('You gain 21 XP.')==1
  assert ls.count('sari-snake takes 1 bleed damage.')==1
  assert not any('stops bleeding' in t or 'dried off' in t or 'no longer confused' in t for t in ls[ls.index('sari-snake is killed by you!'):])
  n.archive(w,w+'-saved')
 finally:n.step(w,'quit')
if __name__=='__main__':
 observed('foe')
 ok=set();success=False;seen=set()
 for i in range(7):
  btn='pad South' if i%2==0 else 'tap L'
  if btn in ok and not ('tap L' in ok and 'pad South' in ok):btn=next(iter({'pad South','tap L'}-ok))
  result=body('turn'+str(i),btn)
  if result:ok.add(btn)
  if result in ['lost','lived']:seen.add(btn)
  if result=='lived':success=True
  if success and len(ok)==2:break
 print('VERDICT',ok,success,seen,flush=True)
