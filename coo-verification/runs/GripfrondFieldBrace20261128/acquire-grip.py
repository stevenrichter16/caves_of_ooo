from walk import walk
from footing import *
from screen import choose_pack_item
s=call('grip-state','ordinary-stump-start')
assert s['zone']=='Overworld.4.4.0' and s['ripe']==2,s
walk(66,17,'stump-dry-approach')
before=call('grip-state','ripe-plant-before')
assert (before['x'],before['y'],before['ripe'])==(66,17,2),before
v=select_ground('RightArrow','ripe-gripfrond-actions')
if not any(a['Command']=='GatherCrop' for a in v['rows']):
    choose(v,'PickTarget:31017')
    v=call('world-actions','ripe-gripfrond-selected')
choose(v,'GatherCrop')
s=call('grip-state','gripfrond-gathered')
assert s['ripe'] is None and s['young']==before['young'],s
wrap=next(i for i in s['wraps'] if i['bp']=='GripfrondWrap' and not i['worn'])
choose_pack_item(wrap['id'],'equip_auto','stump-wrap')
s=call('grip-state','gripfrond-worn')
assert any(i['id']==wrap['id'] and i['worn'] for i in s['wraps']),s
keep('WrapWorn')
assert s['wall']['id']=='30316' and (s['wall']['x'],s['wall']['y'])==(66,18),s
v=select_ground('DownArrow','world-brace-options')
c=next(a['Command'] for a in v['rows'] if a['Command'].startswith('BraceGrip|') and '|30316|' in a['Command'])
choose(v,c)
b=call('grip-state','live-wall-brace')
assert b['brace'] and b['brace']['current'] and b['brace']['equipment']==wrap['id'] and b['brace']['handhold']=='30316',b
assert b['tick']>s['tick'] and (b['x'],b['y'])==(66,17),b
keep('BracedAtStone')
keys('LeftArrow')
m=call('grip-state','walk-releases-brace')
assert (m['x'],m['y'])==(65,17) and m['brace'] is None,m
keep('WrapReadyForEncounter')
print('Earned wrap',wrap['id'],'brace',b['brace'],'move released at',m['tick'],'HP',m['hp'],flush=True)
