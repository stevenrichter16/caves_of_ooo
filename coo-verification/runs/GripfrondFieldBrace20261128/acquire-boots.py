from walk import walk
from footing import *
from screen import choose_pack_item
keys('LeftShift+Comma')
a=call('current','ditch-return-atlas')
assert a['zone']=='WorldMap' and (a['x'],a['y'])==(35,13),a
keys(*(['UpArrow']*5+['Numpad7']))
w=call('current','stump-boots-atlas')
assert w['zone']=='WorldMap' and (w['x'],w['y'])==(34,7),w
keys('LeftShift+Period')
d=call('brace-combat-state','ordinary-stump-boots-arrival')
assert d['zone']=='Overworld.4.4.0' and d['crate'] and any(i['id']=='31000' for i in d['crate']['inventory']),d
crate=d['crate']
walk(crate['x']-1,crate['y']+1,'boots-crate-approach')
v=select_ground('Numpad9','boots-crate-menu')
if any(row['Command']=='PickTarget:30985' for row in v['rows']):
    choose(v,'PickTarget:30985')
    v=call('world-actions','boots-crate-selected')
choose(v,'OpenContainer')
loot=call('pickup-state','boots-in-original-crate')
assert loot['container']=='30985',loot
index=next(i for i,row in enumerate(loot['items']) if row['ID']=='31000')
d=index-loot['cursor']
if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
keys('Enter')
back_out()
s=call('brace-combat-state','boots-taken')
assert any(i['id']=='31000' for i in s['carried']),s
choose_pack_item('31000','equip_auto','stump-boots')
s=call('brace-combat-state','stump-boots-worn')
assert any(i['id']=='31000' for i in s['worn']),s
assert any(i['id']=='31019' for i in s['worn']),s
print('Boots',s['tick'],s['hp'],s['speed'],flush=True)
keep('BootsWorn')
