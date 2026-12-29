from play_helpers import *
s=call('runtime-ready')
assert not s['playing'] and not s['compiling'] and s['root'] is None,s
call(sys.argv[1] if len(sys.argv)>1 else 'fork-local','fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],70)
call('focus');call('input-playtest');call('setup');call('enable-owned-keyboard')
for _ in range(4):
    if not call('boot-state')['boot']: break
    keys('C'); time.sleep(.3)
await_ready(lambda s:s['zone']=='Overworld.17.7.0',70)
s=call('portable-clay-state','started-peat')
print({k:s[k] for k in ('x','y','tick','hp','weight')},flush=True)
