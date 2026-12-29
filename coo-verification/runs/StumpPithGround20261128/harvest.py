from caravan_helpers import *
from caravan_media import snap
now=call('stump-state','before-harvest')
assert now['zone']=='Overworld.4.5.0' and (now['x'],now['y'])==(9,3),now
assert next(x for x in now['crop'] if x['id']=='65121')['stage']==2,now
keys('C')
assert call('current')['mode']=='AwaitingTalkDirection'
keys('Numpad9')
view=call('world-actions','ripe-prismreed-actions')
print([(a['Command'],a['Display']) for a in view['rows']],flush=True)
if not any(a['Command']=='GatherCrop' for a in view['rows']):
    choose(view,'PickTarget:65121')
    view=call('world-actions','ripe-prismreed-choices')
choose(view,'GatherCrop')
now=call('stump-state','after-harvest')
print(now,flush=True)
assert sum(i['n'] for i in now['items'] if i['bp']=='PrismreedPith')==2,now
keep('Harvested')
snap('earned-pith')
