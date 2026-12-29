from importlib import import_module
from play_helpers import *
snap = import_module('caravan-media').snap

before = call('observe-ui','ui-before')
assert before['tick']==5480 and before['hp']==40 and before['barActive']
assert 'En Garde' in before['barCards'],before['barCards']
snap('01-hotbar-ready')
keys('I')
opened=call('observe-ui')
if opened['panel']!=1:
    keys('Tab')
pack=call('observe-ui','ui-pack')
assert pack['pack'] and not pack['barActive'] and pack['panel']==1 and pack['tick']==5480,pack
assert sum(x in pack['paneLabels'] for x in ('Food','Seeds','Documents','Melee Weapons','Armor','Potions','Consumables','Tools','Light Sources'))>=2,pack['paneLabels']
snap('02-inventory-categories')
keys('DownArrow')
item=call('observe-ui','ui-selection')
assert item['pack'] and item['tick']==5480,item
keys('Escape')
keys('1')
used=call('observe-ui','ui-hotbar-cast')
assert used['barActive'] and (used['tick']>5480 or 'Aiming' in used['barCards']),used
assert any(s.startswith('CD ') for s in used['barCards']) or 'Aiming' in used['barCards'],used
snap('03-hotbar-in-use')
print({k:used[k] for k in ('zone','x','y','tick','mode','barCards')},flush=True)
