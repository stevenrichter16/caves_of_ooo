from routes import *
from walk import walk
call('focus')
ready=call('runtime-ready')
if ready['player'] is None:
    call('setup')
    keys('C')
    await_ready(lambda s: s['player'] is not None)
current('ledger-restarted',zone='Overworld.17.5.0',hp=31)
walk(65,5,'tinker-approach')
keys('C','RightArrow')
print(call('world-actions','tinker-interact-menu'),flush=True)
