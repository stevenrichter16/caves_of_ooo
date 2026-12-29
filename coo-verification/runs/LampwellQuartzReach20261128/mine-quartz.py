from footing import *
from walk import walk
from screen import choose_pack_item
s=call('quartz-state','old-lampwell-depth3')
assert s['zone']=='Overworld.12.3.3',s['zone']
keys('LeftShift+Comma')
s=call('quartz-state','lampwell-depth2-arrival')
assert s['zone']=='Overworld.12.3.2' and s['source'] and (s['source']['x'],s['source']['y'])==(74,17),s['source']
walk(73,18,'walk-to-vein')
b=call('quartz-state','natural-vein-before')
v=select_ground('Numpad9','natural-quartz-actions')
if not any(row['Command']=='Harvest' for row in v['rows']):
    choose(v,'PickTarget:68557')
    v=call('world-actions','natural-quartz-selected')
choose(v,'Harvest')
after=call('quartz-state','quartz-gathered')
assert after['source'] is None and sum(i['n'] for i in after['quartz'])>sum(i['n'] for i in b['quartz']),after['quartz']
for item in after['worn']:
    if item['light']: choose_pack_item(item['id'],'unequip','remove-existing-hand-light')
check=call('quartz-state','unlit-quartz-in-pack')
print({k:check[k] for k in ('x','y','tick','hp','ambient','quartz','placed','worn')},flush=True)
assert not any(i['light'] for i in check['worn']) and not check['placed'],check['worn']
keep('QuartzReady')
