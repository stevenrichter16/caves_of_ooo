from play_helpers import *
call('fork-local','fork-receipt')
await_ready(lambda x:x['playing'] and x['owned'],55)
try:
    for action in ('focus','input-playtest','setup','enable-owned-keyboard'): call(action)
    if not call('boot-state')['boot'] and not call('runtime-ready').get('player'):
        call('recover-bootstrap','recovered-title'); assert call('boot-state')['boot']
    time.sleep(.75)
    try:
        keys('C')
    except RuntimeError:
        time.sleep(.8); keys('C')
    await_ready(lambda x:x.get('zone')=='Overworld.11.10.0',55)
    print(call('baseline-buyer','baseline-buyer'),flush=True)
    if (ROOT/'check-buyer-route.cs').exists():
        print(call('check-buyer-route','check-buyer-route'),flush=True)
finally:
    wait_for_keys();call('stop')
    final=await_ready(lambda x:not x['playing'] and x['root'] is None and not x['owned'],45)
    (ROOT/'final-environment.json').write_text(json.dumps(final,indent=2)+'\n')
