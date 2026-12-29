from play_helpers import *
call('stop','spent-old-source-stop')
await_ready(lambda s:not s['playing'] and not s['compiling'] and s['root'] is None,30)
call('fork-early','fork-receipt')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],45)
call('focus');call('input-playtest');call('setup');call('enable-owned-keyboard')
for _ in range(4):
 if not call('boot-state')['boot']:break
 keys('C');time.sleep(.35)
await_ready(lambda s:s['zone']=='Overworld.2.6.0',35)
s=call('current','early-start');print(s['zone'],s['x'],s['y'],s['tick'],s['hp'],flush=True)
keys('LeftShift+Comma','RightArrow','LeftShift+Period')
s=call('current','morrowfast-first');print(s['zone'],s['x'],s['y'],s['tick'],s['hp'],flush=True)
assert s['zone']=='Overworld.3.6.0',s
