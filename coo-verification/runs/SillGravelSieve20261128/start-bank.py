from play_helpers import *
s=call('runtime-ready');assert not s['playing'] and not s['compiling'] and s['root'] is None,s
call(sys.argv[1],sys.argv[2])
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],45)
call('focus');call('input-playtest');call('setup');call('enable-owned-keyboard')
for _ in range(5):
 if not call('boot-state')['boot']:break
 keys('C');time.sleep(.35)
await_ready(lambda s:s['zone']=='Overworld.10.10.0',35)
s=call('bank-state',sys.argv[2]+'-loaded');print(s['tick'],s['hp'],s['deposit'],flush=True)
