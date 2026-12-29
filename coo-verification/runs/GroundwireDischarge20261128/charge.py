from screen import choose_pack_item
from footing import *
s=call('groundwire-state','before-wetting')
assert s['resistance']==50 and s['charge'] is None,s
assert next(i for i in s['pack'] if i['id']=='9873')['volume']==1,s
tonic=next(i for i in s['pack'] if i['name']=='electrified tonic')
view=select_ground('Period','water-underfoot-choices')
for _ in range(3):
    pours=[row['Command'] for row in view['rows'] if row['Command'].startswith('PourLiquidVessel|') and 'water' in row['Display']]
    if pours: break
    targets=[a['Command'] for a in view['rows'] if a['Command']=='ToolGroup|pour out a liquid here' or a['Command']=='PickCell']
    assert targets,view
    choose(view,targets[0])
    view=call('world-actions','water-underfoot-pour')
assert len(pours)==1,view
choose(view,pours[0])
wet=call('groundwire-state','poured-clean-water')
assert wet['wet'] and wet['wet']>.2,wet
assert next(i for i in wet['pack'] if i['id']=='9873')['volume']==0,wet
keys('DownArrow')
shoulder=call('groundwire-state','wet-on-dry-shoulder')
assert (shoulder['x'],shoulder['y'])==(61,8) and shoulder['wet']>.2,shoulder
keep('ScreenWornWet')
choose_pack_item(tonic['id'],'ApplyTonic','electrified-tonic')
s=call('groundwire-state','charged-earned')
print({k:s[k] for k in ('x','y','tick','hp','resistance','charge','duration','wet','stun','blocked')},flush=True)
assert s['charge'] and s['duration'] and not s['blocked'],s
keep('Charged')
