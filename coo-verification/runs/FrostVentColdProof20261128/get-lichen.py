from play_helpers import *
from caravan_helpers import choose,keep
def at(zone,x,y,receipt):
    d=call('current',receipt)
    print({k:d[k] for k in ('zone','x','y','tick','hp','mode')},flush=True)
    assert (d['zone'],d['x'],d['y'])==(zone,x,y) and d['hp']>0,d
    return d
d1='Overworld.12.3.1'
at(d1,40,12,'d1-before-route')
keys(*(['LeftArrow']*5+['Numpad1']+['LeftArrow']*12+['Numpad7']*3))
at(d1,19,10,'d1-crate-adjacent')
keys('C','LeftArrow')
view=call('world-actions','d1-crate-overview')
if not any(row['Command']=='OpenContainer' for row in view['rows']):
    choose(view,'PickTarget:64933')
    view=call('world-actions','d1-crate-actions')
choose(view,'OpenContainer')
v=call('pickup-state','d1-crate-provenance')
assert v['open'] and v['container']=='64933',v
index=next(i for i,r in enumerate(v['items']) if r['ID']=='64944' and r['BlueprintName']=='FrostLichen')
print(v,flush=True)
if index!=v['cursor']: keys(*(['DownArrow']*(index-v['cursor'])))
keys('Enter')
if call('pickup-state','d1-crate-after')['open']: keys('Escape')
at(d1,19,10,'d1-lichen-collected')
keep('EarnedLichen')
