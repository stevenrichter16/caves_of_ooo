from play_helpers import *
if (ROOT/'refine-before-next-play').exists():
    sys.exit(12)
assert not call('final-environment')['changing']
call(sys.argv[1] if len(sys.argv)>1 else 'fork-local','fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],50)
call('focus')
call('setup')
call('input-playtest')
time.sleep(.35)
if call('boot-state')['boot']: keys('C')
for _ in range(8):
    if not call('boot-state')['boot']: break
    keys('Enter')
await_ready(lambda s:s['playing'] and s['player'] is not None and s['zone'] is not None,50)
state=call('current','last-private-start'); print({k:state[k] for k in ('zone','x','y','tick','hp','mode')},flush=True)
