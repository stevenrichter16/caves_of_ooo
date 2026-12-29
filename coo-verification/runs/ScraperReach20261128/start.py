from play_helpers import *
base=sys.argv[1] if len(sys.argv)>1 else 'fork-existing'
s=call('runtime-ready')
assert not s['playing'] and not s['compiling'] and s['root'] is None,s
call(base,'fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],65)
call('focus');call('input-playtest');call('setup');call('enable-owned-keyboard')
for _ in range(5):
 if not call('boot-state')['boot']:break
 keys('C');time.sleep(.28)
await_ready(lambda s:s['player'] is not None and s['zone'] is not None,70)
print(call('current','loaded-'+base),flush=True)
