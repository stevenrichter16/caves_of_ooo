from work import *
from clay_prep_entry import pick_torch,count_clay
before=state('before-pumped-oil-use')
assert obj(before,FLASK)['liquid']=='oil' and obj(before,FLASK)['volume']==1 and count_clay(before)==1
if obj(before,TORCH)['held']==before['actor']:
    pack_action(TORCH,'drop','torch-ready-to-extinguish')
keys('C','Period')
menu=call('world-actions','ground-torch-extinguish')
choose(aims(menu,TORCH,'ExtinguishTorch'),'ExtinguishTorch')
pick_torch()
dark=state('pumped-oil-torch-dark')
assert obj(dark,TORCH)['held']==dark['actor'] and not obj(dark,TORCH)['flame']
refuel=pack_action(FLASK,lambda r:r['command'].startswith('RefuelVesselTorch|9873|'+TORCH+'|'),'pumped-oil-refuel-menu')
paid=state('exact-torch-refueled')
gain=obj(paid,TORCH)['fuel']-obj(dark,TORCH)['fuel']
assert paid['tick']==dark['tick']+10 and abs(gain-25)<.02 and obj(paid,FLASK)['volume']==0 and count_clay(paid)==1
assert not obj(paid,TORCH)['flame'] and obj(paid,'15135')['volume']==12
print('Pumped oil refueled torch',gain,paid['tick'],paid['hp'],flush=True)
keep('PumpedClayAndFuel')
