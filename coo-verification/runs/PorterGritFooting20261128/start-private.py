from play_helpers import *
assert not call('final-environment')['changing']
print(call('fork-carrying','fork-receipt'),flush=True)
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],48)
call('focus')
call('setup')
call('input-playtest')
time.sleep(.35)
if call('boot-state')['boot']: keys('C')
for _ in range(8):
    if not call('boot-state')['boot']: break
    keys('Enter')
await_ready(lambda s:s['playing'] and s['player'] is not None and s['zone'] is not None,42)
p=call('route-probe','route-before')
print(p,flush=True)
assert p['tick']==1060 and p['worker']==p['custody'],p
