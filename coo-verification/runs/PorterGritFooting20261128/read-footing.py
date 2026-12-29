from play_helpers import *
assert not call('final-environment')['changing']
call('fork-treated','reader-fork')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],45)
call('focus')
call('setup')
call('input-playtest')
time.sleep(.35)
if call('boot-state')['boot']: keys('C')
for _ in range(8):
    if not call('boot-state')['boot']: break
    keys('Enter')
await_ready(lambda s:s['player'] is not None and s['playing'],45)
keys('L','LeftArrow')
state=call('current','reader-live-state')
assert state['mode']=='Look' and state['tick']==1070,state
p=ROOT/'screens/current.png'
p.unlink(missing_ok=True)
call('capture')
for _ in range(40):
    if p.is_file() and p.stat().st_size>0:
        time.sleep(.1)
        p.replace(ROOT/'screens/02-continued-porter-and-footing.png')
        break
    time.sleep(.15)
else: raise RuntimeError('Footing screenshot missing')
keys('Escape')
assert call('current')['tick']==1070
call('stop','reader-stop')
await_ready(lambda s:not s['playing'] and s['root'] is None,45)
print(call('final-environment','cleanup-final'),flush=True)
