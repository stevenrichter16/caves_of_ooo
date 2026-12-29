from play_helpers import *
import shutil

def checkpoint(label):
    keys('F5');time.sleep(.55)
    subprocess.run([sys.executable,'archive.py',label,'fork-receipt.json','50e670c30b6d48feb82756df64bd1cbc'],check=True,capture_output=True)

def state(label):
    s=call('site-state',label)
    print(label,{k:s[k] for k in ('x','y','tick','hp','xp','boxHP','stock','attackActor','attempted','intercepted','defenseAt','corpses')},flush=True)
    return s

def fork(script, label):
    wait_for_keys();call('stop')
    await_ready(lambda x:not x['playing'] and x['root'] is None and not x['owned'],45)
    call(script,'fork-receipt'); shutil.copyfile(ROOT/'fork-receipt.json',ROOT/f'{label}-fork.json')
    await_ready(lambda x:x['playing'] and x['owned'],55)
    for action in ('focus','input-playtest','setup','enable-owned-keyboard'): call(action)
    if not call('boot-state')['boot'] and not call('runtime-ready').get('player'):
        call('recover-bootstrap',f'{label}-recovered-title'); assert call('boot-state')['boot']
    keys('C');await_ready(lambda x:x.get('zone')=='Overworld.2.5.0',55)

s=state('pending-fresh-continue'); assert s['tick']==9730 and s['attackActor']=='urqu:-1:s2' and not s['attempted'] and s['boxHP']==14,s
m=call('cover-east','east-geometry-only');print(m,flush=True)
state('protected-matched-start')
keys('Period');s=state('protected-terminal');assert s['tick']==9740 and s['attempted'] and s['intercepted'] and s['boxHP']==14,s
assert s['corpses'][0]['source']=='urqu:-1:s2' and s['corpses'][0]['yield']=='VenomGland' and s['corpses'][0]['killer']=='71585',s
checkpoint('ProtectedTerminal')
