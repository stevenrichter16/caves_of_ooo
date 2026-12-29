from caravan_helpers import *
from screen import choose_pack_item
from caravan_media import snap
from walk import walk
s=call('road-state');assert s['paid'] and len(s['torch'])==2 and s['hp']>=30,s
id=s['torch'][0]['ID']
walk(48,11,'back-to-east-road')
choose_pack_item(id,'drop','set-a-torch-beside-the-lamp')
laid=call('road-state','set-down-torch')
assert any(e['ID']==id and (e['x'],e['y'])==(48,11) and e['fuel']>0 and e['light'] for e in laid['nearby']),laid
keys('C','Period')
menu=call('world-actions','torch-ground-actions')
if not any(a['Command']=='ExtinguishTorch' for a in menu['rows']):
    choose(menu,'PickTarget:'+id)
    menu=call('world-actions','torch-exact-ground-actions')
choose(menu,'ExtinguishTorch')
base=call('road-state','dark-at-paid-road')
assert any(e['ID']==id and (e['x'],e['y'])==(48,11) and e['fuel']>0 and e['light']==False for e in base['nearby']),base
keys('C','U')
menu=call('world-actions','old-paid-lamp-menu');print(menu,flush=True)
assert not any(a['Command'].startswith('LightTorchAtWick|') for a in menu['rows']),menu
snap('01-old-paid-lamp')
back_out()
keep('DarkAtPaidRoad')
call('stop','old-stop')
await_ready(lambda s:not s['playing'] and not s['compiling'] and s['root'] is None,45)
