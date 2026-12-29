from frost_actions import *
from caravan_helpers import keep
before=state('before-emptying-brine')
assert item(before,'64944')['BlueprintName']=='FrostLichen'
assert item(before,'10242')['volume']==12 and item(before,'9873')['volume']==1
world_action('RightArrow',lambda c:c.startswith('PourLiquidVessel|brine|12|'),'neutral-brine-menu')
d=state('after-emptying-brine')
assert item(d,'10242')['volume']==0 and item(d,'9873')['volume']==1,d
back_out()
keys('I','Tab','Tab','Tab','Tab','P')
v=call('recipes-view','frost-press-preview')
index=next(i for i,r in enumerate(v['rows']) if r['command']=='PressProofing' and 'cold-proofing' in str(r).lower())
indices=[i for i,r in enumerate(v['rows']) if not r['header']]
delta=indices.index(index)-indices.index(v['cursor'])
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
v=call('recipes-view','frost-press-selected')
assert v['cursor']==index and any('+35 cold resist' in line for line in v['labels']),v
keys('Enter')
d=state('after-pressing-lichen')
assert len([i for i in d['pack'] if i['ID']=='64944'])==0 and item(d,'10242')['volume']==2 and item(d,'10242')['liquid']=='cold-proofing' and item(d,'9873')['volume']==1,d
back_out()
keep('PressedLichen')
