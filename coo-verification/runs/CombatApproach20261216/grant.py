from yard import *
import re
def launch(case):
 w='grant-'+case
 with session(w,'yard-save') as i:
  b=act(i,'watch;grant-check '+case+';charge;tap Digit4;wait .24;tap Numpad4;wait .31','ask')
  assert mode(b)=='AwaitingAttackConfirm' and tick(b)==5530
  z=act(i,'tap Y;wait .9;charge;grant-check after','result',True)
  print(w,mode(z),place(z),who(z),brief(z)[-3:],flush=True)
  a=(r/i/'grant.txt').read_text().splitlines()
  orig=re.search(r'id=(\S+) slot=(\d+)',a[0]).groups()
  assert tick(z)==5540 and 'at=56,18' in z and any('HP 30/30' in s for s in who(z))
  assert 'You (Charging Strike)' not in z and 'dropped' in a[1]
  assert 'remaining=29' in a[-1] if case=='immediate' else 'detachedRemaining=29' in a[-1],a
  assert not (r/i/'contacts.txt').exists() or '2707 you ' not in (r/i/'contacts.txt').read_text()
  n.archive(i,w+'-save')
 with session('cont-'+w,w+'-save') as i:
  z=act(i,'watch;charge;grant-check restore;charge;wait .16','continued')
  a=(r/i/'grant.txt').read_text().splitlines()
  assert tick(z)==5540 and 'at=56,18' in z and any('HP 30/30' in s for s in who(z))
  assert re.search(r'id=(\S+) slot=(\d+)',a[-1]).groups()==orig,a
  assert 'remaining=29' in a[-1],a
  print('Kept',w,a,flush=True)
  assert 'detachedRemaining=29' in a[0] if case=='drop' else 'remaining=29' in a[0],a
for s in sys.argv[1:]:launch(s)
