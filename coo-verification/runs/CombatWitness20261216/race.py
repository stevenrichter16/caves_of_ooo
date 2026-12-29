from circuit import *
w='racing';kind='PaleStalker'
with session(w,'../CombatGear20261216/proof-cancel-save') as j:
 b=current(j,kind,'ear-setup '+kind+' fast','setup')
 a=current(j,kind,'tap Numpad7','after',True)
 n.archive(j,w+'-save')
assert "pending=True" in log(w)
renew(w,'after.txt',kind,'tap Period',True)
with session('racing-quiet', w+'-save') as j:
 current(j,kind,'wait .16','loaded')
 current(j,kind,'tap Numpad6','felt',True)
assert "pending=True" in (r/'racing-again'/'phase.txt').read_text().splitlines()[0]
assert 'target=True' in log(w+'-again') and 'pending=False' in log(w+'-again')
assert 'target=False' in log('racing-quiet') and 'pending=False' in log('racing-quiet') and 'hush=True' in log('racing-quiet')
