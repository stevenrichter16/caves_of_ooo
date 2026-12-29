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

import json
original=json.loads((ROOT/'recovered-gland.json').read_text())['data']['result']
fork('fork-recovered','recovered-fresh')
try:
    s=state('recovered-fresh-continue')
    matched=('zone','x','y','tick','hp','xp','box','boxHP','stock','AttackerID','attackActor','attempted','intercepted','defense','defenseAt','pack','corpses')
    assert {k:s[k] for k in matched}=={k:original[k] for k in matched},s
    keys('I')
    view=call('pack-cursor')
    for _ in range(5):
        if view['panel']==1: break
        keys('Tab');view=call('pack-cursor')
    assert view['panel']==1,view
    keys('Slash','V','E','N','O','M','Enter')
    view=call('pack-cursor','fresh-gland-in-pack')
    assert view['rows'][view['cursor']]['bp']=='VenomGland',view
    call('capture');time.sleep(.55);shutil.copyfile(ROOT/'screens/current.png',ROOT/'screens/04-recovered-continue.png')
finally:
    wait_for_keys();call('stop')
    final=await_ready(lambda x:not x['playing'] and x['root'] is None and not x['owned'],45)
    (ROOT/'final-environment.json').write_text(json.dumps(final,indent=2)+'\n')
