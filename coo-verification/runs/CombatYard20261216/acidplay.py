from verifyheld import *
origin='../CombatRetreat20261216/dew1-end'
def expose(w,rinse):
 start(w,origin)
 try:
  st=shot(w,'','initial');report(st)
  assert 'at=54,17 tick=3700 hp=16 ' in st and 'RootedEffect 3' in st and 'AcidicEffect' in st,st[:240]
  if rinse:
   pack(w);rows=inventory_rows(w);print(rows,flush=True)
   name=next(v.strip().lower() for v in rows if v.startswith(' ') and 'flask' in v.lower() and 'tonic' not in v.lower())
   select(w,name);print(itemopts(w),flush=True)
   choose(w,'rinse acid');capture(w,'choice');game(w)
   before=shot(w,'','cancelled')
   assert brief(before)==brief(st)
   n.archive(w,w+'-cancel');assert proof(w+'-cancel')==proof(origin)
   pack(w);select(w,name);choose(w,'rinse acid')
   n.step(w,'tap Enter;wait 0.60');game(w)
   done=shot(w,'','rinsed')
  else:done=shot(w,'tap Period;wait 0.64','wait')
  report(done)
  assert 'at=54,17 tick=3710 ' in done and 'RootedEffect 2' in done and 'hp=0 ' not in done,done[:410]
  assert done.startswith('input=Normal\n')
  assert ('AcidicEffect' in brief(done))!=rinse
  if rinse:assert 'WetEffect' in brief(done)
  n.archive(w,w+'-paid')
  old=proof(origin)[-1]
  assert proof(w+'-paid')[-1]==[(i,bp,ct,9 if i=='9873' and rinse else val) for i,bp,ct,val in old]
 finally:n.step(w,'quit')
 w2=w+'-again';start(w2,w+'-paid')
 try:
  kept=shot(w2,'','continued');report(kept)
  assert sorted(brief(kept).splitlines())==sorted(brief(done).splitlines()),(brief(kept),brief(done))
  n.archive(w2,w+'-kept');assert proof(w+'-paid')==proof(w+'-kept')
 finally:n.step(w2,'quit')
if __name__=='__main__':
 expose('waitacid',False)
 expose('rinseacid',True)
 print('Matched Wait, rinse, cancel and Continue')
