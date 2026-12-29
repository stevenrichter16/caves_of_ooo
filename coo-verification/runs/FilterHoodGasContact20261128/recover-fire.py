from walk import walk
from screen import choose_pack_item
from caravan_helpers import *
def select_keys(seq):keys(*seq)
start=call('torch-state','hood-stage-start')
assert start['hood'] and start['zone']=='Overworld.17.7.0',start
keys('LeftShift+Comma')
atlas=call('current','hood-peat-atlas')
assert (atlas['x'],atlas['y'])==(47,10) and atlas['zone']=='WorldMap',atlas
keys(*(['Numpad1']*3+['LeftArrow']*4))
atlas=call('current','hood-sill-atlas')
assert (atlas['x'],atlas['y'])==(40,13) and atlas['zone']=='WorldMap',atlas
keys('LeftShift+Period')
s=call('torch-state','sill-torch-spot')
assert s['zone']=='Overworld.10.10.0' and s['torch']['lit'],s
t=s['torch']; print('Sill torch',t,flush=True)
walk(t['x'],t['y'],'recover-original-torch')
keys('G')
s=call('torch-state','torch-carried')
assert s['torch']['carried'] and s['torch']['lit'],s
choose_pack_item('15122','unequip','screen-stowed')
choose_pack_item(t['id'],'equip_auto','old-torch-held')
s=call('torch-state','torch-held')
assert s['torch']['worn'] and s['torch']['lit'] and s['hood'],s
keep('TorchHeld')
keys('LeftShift+Comma')
atlas=call('current','hood-sill-departure')
assert (atlas['x'],atlas['y'])==(40,13) and atlas['zone']=='WorldMap',atlas
keys(*(['Numpad9']*2+['RightArrow']*3))
atlas=call('current','hood-brine-atlas')
assert (atlas['x'],atlas['y'])==(45,11) and atlas['zone']=='WorldMap',atlas
keys('LeftShift+Period')
s=call('gas-state','brine-arrival')
assert s['zone']=='Overworld.15.8.0' and s['torch']['lit'] and s['torch']['equipped'],s
print('Brine',s['x'],s['y'],s['tick'],s['hp'],s['torch'],flush=True)
