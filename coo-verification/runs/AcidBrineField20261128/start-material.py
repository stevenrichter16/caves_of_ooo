from play_helpers import *
s=call('runtime-ready')
assert not s['playing'] and not s['compiling'] and s['root'] is None,s
call('fork-local','fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],55)
call('focus');call('input-playtest');call('setup');call('enable-owned-keyboard')
for _ in range(4):
    if not call('boot-state')['boot']:break
    keys('C');time.sleep(.45)
await_ready(lambda s:s['zone']=='Overworld.15.8.0',35)
base=call('material-state','native-first')
assert base['tick']==6590,base
print(base, flush=True)
