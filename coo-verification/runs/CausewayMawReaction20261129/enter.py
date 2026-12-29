from prepare import *
from approach import hidden_walk

view=call('world-actions')
action=next(r['Command'] for r in view['rows'] if r['Command']=='Harvest' and not r['IsDisabled'])
choose(view,action)
back_out()
s=state('earned-four-timber')
assert sum(v['units'] for v in s['pack'] if v['BlueprintName']=='SalvagedTimber')==4,s
print(call('craft-kits','crafted-from-four-timber'),flush=True)
keys('LeftShift+Comma','RightArrow','RightArrow','LeftShift+Period')
s=state('new-causeway')
assert s['zone']=='Overworld.19.7.0' and s['roster']=='sealed',s
print(call('screen','controlled-opaque-screen'),flush=True)
hidden_walk()
s=state('before-placing-at-bank')
assert (s['x'],s['y'])==(15,19),s
