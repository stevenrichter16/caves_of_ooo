from play_helpers import *
from walk import walk
s=call('runtime-ready')
assert not s['playing'] and not s['compiling'] and s['root'] is None,s
call('fork-local','fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],45)
call('focus')
call('setup')
call('input-playtest')
assert call('boot-state')['boot']
keys('C')
await_ready(lambda s:s['player'] is not None and s['zone'] is not None,35)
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
