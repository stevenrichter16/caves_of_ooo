from play_helpers import *
from caravan_helpers import keep
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
v=call('rim-state','before-coat')
assert v['shock']==0 and v['hp']>0 and any(i['ID']=='9873' and i['liquid']=='shock-proofing' and i['volume']==1 for i in v['pack']),v
mode=call('current')['mode']
if mode!='Normal':
    keys('Escape')
    assert call('current')['mode']=='Normal'
keys('I','Tab')
state=call('pack-cursor','flask-pack-rows')
assert state['panel']==1,state
choices=[i for i,r in enumerate(state['rows']) if r['id'] is not None]
target=next(i for i in choices if state['rows'][i]['id']=='9873')
delta=choices.index(target)-choices.index(state['cursor'])
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
state=call('pack-cursor','flask-selected')
assert state['rows'][state['cursor']]['id']=='9873',state
keys('Enter')
view=call('pack-cursor','flask-coat-actions')
idx=next(i for i,r in enumerate(view['actions']) if r['command'].startswith('CoatGarment|') and '2704' in r['command'])
delta=idx-view['popupCursor']
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
view=call('pack-cursor','selected-buckler-coat')
assert view['popupCursor']==idx
snap('05-coat-buckler')
keys('Enter')
after=call('rim-state','after-coat')
print('Coated',after['shock'],after['tick'],after['hp'],after['coatDuration'],flush=True)
assert after['shock']==35
assert 0<after['coatDuration']<=100
assert next(p for p in after['pack'] if p['ID']=='9873')['volume']==0
assert next(i for i in after['worn'] if i['ID']=='2704')['coat'][0]['Kind']=='electric'
for _ in range(3):
    if call('current')['mode']=='Normal': break
    keys('Escape')
keep('CoatedAtRim')
