from play_helpers import *
from walk import walk
s=call('runtime-ready')
assert not s['playing'] and not s['compiling'] and s['root'] is None,s
call('fork-local','fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],45)
call('focus')
call('input-playtest')
call('setup')
call('enable-owned-keyboard')
assert call('boot-state')['boot']
for _ in range(4):
    if not call('boot-state')['boot']: break
    keys('C')
    time.sleep(.45)
await_ready(lambda s:s['zone']=='Overworld.17.7.0',35)
begin=call('portable-clay-state','peat-start')
assert (begin['x'],begin['y'],begin['tick'])==(63,7,3020),begin
assert not any(e['BlueprintName']=='FireClay' and e['held']==begin['actor'] for e in begin['objects']),begin
walk(53,4,'walk-to-shed-pools')
at=call('portable-clay-state','at-shed-pools')
assert at['hp']>0 and at['mode']=='Normal', at
assert all(e['volume']==12 for e in at['objects'] if e['ID'] in ('15135','15136')),at
keys('C','Y')
m=call('world-actions','pool-one-menu')
print(m,flush=True)
