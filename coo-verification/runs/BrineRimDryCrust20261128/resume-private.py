from play_helpers import *
def retry(n):
    for _ in range(5):
        try:
            return call(n)
        except RuntimeError:
            time.sleep(.6)
    raise RuntimeError(n)
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],50)
for script in ('focus','setup','input-playtest'):
    retry(script)
if call('boot-state')['boot']: keys('C')
for _ in range(8):
    if not call('boot-state')['boot']: break
    keys('Enter')
await_ready(lambda s:s['playing'] and s['player'] is not None and s['zone'] is not None,50)
state=call('current','last-private-start')
print({k:state[k] for k in ('zone','x','y','tick','hp','mode')},flush=True)
