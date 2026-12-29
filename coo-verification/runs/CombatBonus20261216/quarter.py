from live import *
where='../CourtesyStepAsideAudit20261201/station-resumed'
def quarter(w):
 with session(w,where) as j:
  a=state(j);(r/w/'initial.txt').write_text(a);print(place(a),flush=True)
  assert 'Darret Colwick, quartermaster 56,19' in a and 'Follow Through' in a
  b=act(w,'tap Numpad1;wait .2','ordinary')
  assert 'step aside' in brief(b)[-1] and snapshots(a)==snapshots(b)
  c=act(w,'tap Digit3;wait .26;tap Numpad1;wait .39','skill')
  print('modal',[l[:250] for l in c.splitlines() if 'Confirm attack' in l],brief(c)[-3:],flush=True)
  capture(w,'darret')
  assert mode(c)=='AwaitingAttackConfirm' and snapshots(c)==snapshots(a)
  z=act(w,'tap N;wait .23;tap C;tap Numpad1;wait .31','courtesy')
  capture(w,'options')
  choices=(r/w/'options.labels.txt').read_text().splitlines()
  key=n.key(choices,'ask to step aside')
  e=act(w,'tap '+key+';wait .71','after',True)
  print('step',brief(e)[-5:],flush=True)
  assert mode(e)=='Normal' and tick(e)>tick(a) and 'Darret Colwick, quartermaster 56,19' not in e
  n.archive(w,w+'-save')
 with session(w+'-again',w+'-save') as j:
  c=state(j);(r/j/'continued.txt').write_text(c)
  assert mode(c)=='Normal' and snapshots(e)==snapshots(c)
  b=act(j,'tap Numpad1;wait .52','through',True)
  assert 'at=56,19 ' in b
if __name__=='__main__':quarter(sys.argv[1])
