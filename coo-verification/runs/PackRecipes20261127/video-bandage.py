from play_helpers import *
from importlib.machinery import SourceFileLoader
m=SourceFileLoader('record_game',str(ROOT/'record-game.py')).load_module()
before=call('recipes-view','bandage-before')
assert before['panel']==4,before
orig=next(x for x in before['items'] if x['bp']=='KnotflaxCord')
if before['subtab']=='Recipes': 
    keys('B')
video=m.record('make-a-knotflax-bandage',26)
keys('P','DownArrow')
blocked=call('recipes-view','bandage-unavailable')
assert blocked['rows'][blocked['cursor']]['name']=='serrated_kit' and blocked['rows'][blocked['cursor']]['disabled']
m.snap('04-missing-material')
keys('Enter')
refusal=call('recipes-view','serrated-refused')
assert refusal['tick']==before['tick'] and refusal['cursor']==blocked['cursor']
keys('DownArrow','DownArrow')
view=call('recipes-view','bandage-ready')
names=[r['name'] for r in view['rows']]
assert view['subtab']=='Recipes' and view['rows'][view['cursor']]['name']=='bandage',view
assert 'braid_binding' in names and view['tick']==before['tick']
m.snap('05-medical-supplies')
time.sleep(1)
keys('Enter')
state=call('current','bandage-world')
a=call('recipes-view','bandage-after')
assert state['mode']=='Normal' and a['tick']==before['tick']+10,(state,a)
assert not any(x['id']==orig['id'] for x in a['items']),a
out=next(x for x in a['items'] if x['bp']=='KnotflaxBandage')
print('Made exact KnotflaxBandage',out['id'],'from',orig['id'],'tick',view['tick'],'to',a['tick'],flush=True)
m.snap('06-bandage-crafted')
m.encode('make-a-knotflax-bandage',video)
