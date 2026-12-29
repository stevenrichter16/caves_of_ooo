from play_helpers import *
for _ in range(40):
    try:
        status=call('compiled')
        if status['loaded'] and not status['compiling'] and not status['playing']:break
    except RuntimeError: pass
    time.sleep(.35)
else:raise RuntimeError('Native buyer assembly is not ready')
call('fork-local','fork-receipt')
await_ready(lambda x:x['playing'] and x['owned'],55)
for action in ('focus','input-playtest','setup','enable-owned-keyboard'):call(action)
if not call('boot-state')['boot'] and not call('runtime-ready').get('player'):
    call('recover-bootstrap','recovered-title');assert call('boot-state')['boot']
try:
    keys('C')
except RuntimeError:
    time.sleep(.8);keys('C')
await_ready(lambda x:x.get('zone')=='Overworld.11.10.0',55)
print(call('stage-buyer','stage-buyer'),flush=True)
print(call('buyer-state','buyer-initial'),flush=True)
