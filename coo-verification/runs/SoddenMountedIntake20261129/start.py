from play_helpers import *
state=call('runtime-ready')
assert not state['playing'] and not state['compiling'] and state['root'] is None, state
call('fork-archive','fork-receipt')
await_ready(lambda state:state['playing'] and state['owned'],55)
for step in ('focus','input-playtest','setup','enable-owned-keyboard'):
    call(step)
if not call('boot-state')['boot'] and not call('runtime-ready').get('player'):
    call('recover-bootstrap','recovered-title')
if call('boot-state')['boot']:
    keys('C')
try:
    state=await_ready(lambda v:v.get('zone')=='Overworld.17.7.0' and v.get('player')=='2699',12)
except RuntimeError:
    if not call('runtime-ready')['player'] and not call('boot-state')['boot']:
        call('recover-bootstrap','delayed-bootstrap')
    if call('boot-state')['boot']:
        keys('C')
    state=await_ready(lambda v:v.get('zone')=='Overworld.17.7.0' and v.get('player')=='2699',24)
current=call('bank-state','earned-pump')
print(json.dumps(current))
