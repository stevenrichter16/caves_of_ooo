from footing import *
from walk import walk
initial=call('gas-state')
assert initial['zone']=='Overworld.15.8.0' and initial['gas'] is None,initial
if (initial['x'],initial['y'])!=(43,12):
    if (initial['x'],initial['y'])==(40,12): keys(*(['RightArrow']*3))
    else: walk(43,12,'brine-approach')
s=call('gas-state','at-mire-before-fire')
assert (s['x'],s['y'])==(43,12) and s['gas'] is None,s
m=next(i for i in s['items'] if i['id']=='11384')
assert (m['x'],m['y'])==(44,12) and m['visible'],m
v=select_ground('RightArrow','natural-mire-actions')
c=next((i['Command'] for i in v['rows'] if i['Command'].startswith('TouchTorch|') and '|11384|' in i['Command']),None)
if c is None:
    choose(v,'PickTarget:11384')
    v=call('world-actions','natural-mire-selected')
    c=next(i['Command'] for i in v['rows'] if i['Command'].startswith('TouchTorch|') and '|11384|' in i['Command'])
choose(v,c)
s=call('gas-state','natural-ignition')
print('Ignition',s['tick'],s['hp'],s['gas'],flush=True)
cloud=None
for n in range(5):
    cloud=next((i for i in s['items'] if i['gasId']=='marsh-gas' and i['creator']=='11384'
                and (i['x'],i['y'])==(44,12) and i['density']>0 and i['visible']),None)
    if cloud: break
    assert s['gas'] is None and s['hp']>=35,s
    keys('Period')
    s=call('gas-state','wait-for-first-plume-'+str(n+1))
assert cloud and s['gas'] is None and s['hp']>=35,(cloud,s)
print('Visible plume',cloud,'approach HP',s['hp'],'tick',s['tick'],flush=True)
keep('FirstPlume')
