from ore_reader import *
inventory_search('dagger')
keys('Enter')
r=call('inventory-state','dagger-equip-menu')
assert r['actions'] is not None,r
idx=next(i for i,v in enumerate(r['actions']) if 'Command=Equip ' in v)
keys(chr(ord('A')+idx))
r=call('equip-target','dagger-equip-picker')
print(r,flush=True)
if r['picker']: keys('Enter')
close_inventory()
s=call('enhancement-state','dagger-wielded')
assert s['weapon']=='2703' and s['slot'] is not None and s['bonus']==6,s
print(s,flush=True)
