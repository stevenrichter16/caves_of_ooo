from journey import *
at_yard='../CombatYard20261216/'
at_tally='../CourtesyStepAsideAudit20261201/'
def brief(s):return [l[5:] for l in s.splitlines() if l.startswith("log: ")]
def warden():
 with session('warden',at_yard+'next-adjacent') as w:
  first=state(w)
  s=checkpoint(w,'tap S;wait .33','refusal','at=39,18 tick=70 hp=40')
  print(brief(s)[-2:],flush=True)
  assert "can't get past Kesset Rillpost" in brief(s)[-1] and "step aside" not in brief(s)[-1]
  n.step(w,'tap Down;wait .25')
  assert brief(state(w))==brief(s) and 'at=39,18 tick=70 hp=40' in state(w)
  s,l=panel(w,'tap C;tap S;wait .25','interact')
  assert 'chat' in l and 'examine' in l and 'step aside' not in l.lower()
  n.step(w,'tap Escape;wait .25')
  assert 'at=39,18 tick=70 hp=40' in state(w)
  n.archive(w,'warden-held')
 with session('reloaded','warden-held') as w:
  assert 'at=39,18 tick=70 hp=40' in state(w)
  n.step(w,'tap W;wait .53')
  assert 'at=39,17 tick=80' in state(w),state(w)[:150]
  n.archive(w,'other-way')
def pad():
 with session('gamepad',at_yard+'next-adjacent') as w:
  n.step(w,'padstep 0 -1;wait .26')
  s=state(w);print('pad',s.splitlines()[1],brief(s)[-1],flush=True)
  assert 'at=39,18 tick=70 hp=40' in s and "can't get past Kesset" in brief(s)[-1]
def enemy():
 with session('hostile',at_yard+'checked-haul-save') as w:
  print('before',state(w).splitlines()[1],flush=True)
  n.step(w,'tap D;wait .77')
  s=state(w);print('enemy',s.splitlines()[1],brief(s)[-5:],flush=True)
  assert "can't get past" not in s and 'tick=497 ' not in s
def resident(wname='resident'):
 with session(wname,at_tally+'station-resumed') as w:
  old=state(w);print('resident',old.splitlines()[1],flush=True)
  s=checkpoint(w,'tap Numpad1;wait .3','request')
  print(brief(s)[-2:],flush=True)
  assert "step aside" in brief(s)[-1] and old.splitlines()[1]==s.splitlines()[1]
  s,l=panel(w,'tap C;tap Numpad1;wait .29','ask')
  key=n.key(l.splitlines(),'ask to step aside')
  s=checkpoint(w,'tap '+key+';wait .63','passage')
  print(brief(s)[-2:],flush=True)
  assert s.startswith('input=Normal') and 'at=57,18 ' in s
  n.archive(w,'gap')
 with session('reopen','gap') as w:
  s=checkpoint(w,'tap Numpad1;wait .6','through','at=56,19 ')
  print(brief(s)[-2:],flush=True)
  n.archive(w,'through-saved')
if __name__=='__main__':
 for arg in sys.argv[1:]:globals()[arg]()
