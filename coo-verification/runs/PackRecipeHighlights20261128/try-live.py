from play_helpers import *
branch = sys.argv[1]
assert not call('final-environment')['changing']
r=subprocess.run([sys.executable,str(ROOT/'fork.py'),branch],text=True,capture_output=True,check=True)
(ROOT/'play-fork.json').write_text(r.stdout)
print('Started isolated Continue', branch, flush=True)
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],45)
call('focus')
call('setup')
call('input-playtest')
time.sleep(.35)
if call('boot-state')['boot']:
    keys('C')
for attempt in range(8):
    if not call('boot-state')['boot']: break
    keys('Enter')
assert not call('boot-state')['boot']
state=call('current','start-state')
print('Ready',state['zone'],state['tick'],state['hp'],state['mode'],flush=True)
keys('I','Tab','Tab','Tab','Tab')
state=call('recipes-view','initial-pack')
assert state['panel']==4,state
print('Crafting available',[(i['bp'],i['count']) for i in state['items']],flush=True)
