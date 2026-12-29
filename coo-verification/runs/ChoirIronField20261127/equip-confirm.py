from ore_reader import *
r=call('inventory-state','dagger-menu-confirm')
idx=next(i for i,v in enumerate(r['actions']) if 'Command=equip_auto ' in v)
keys(chr(ord('A')+idx))
close_inventory()
s=call('enhancement-state','dagger-wielded')
assert s['weapon']=='2703' and s['slot'] is not None and s['bonus']==6,s
print(s,flush=True)
call('combat-diagnostics')
r=call('census','cinder-snake-control-ready')
print([e for e in r['relevant'] if e['BlueprintName']=='SariSnake'],flush=True)
