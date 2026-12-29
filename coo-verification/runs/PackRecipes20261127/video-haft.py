from play_helpers import *
from importlib.machinery import SourceFileLoader
m=SourceFileLoader('record_game',str(ROOT/'record-game.py')).load_module()
before=call('recipes-view','haft-before')
assert before['panel']==4,before
if before['subtab']!='Forge':
    keys('F')
timber=next(x for x in before['items'] if x['bp']=='SalvagedTimber')
video=m.record('shape-a-field-haft',24)
keys('P')
v=call('recipes-view','haft-ready')
assert v['subtab']=='Recipes' and v['rows'][v['cursor']]['name']=='shape_haft' and v['rows'][v['cursor']]['id']==timber['id'],v
assert v['tick']==before['tick']
m.snap('01-weapon-parts')
time.sleep(1.5)
keys('Enter')
state=call('current','haft-crafted-world')
a=call('recipes-view','haft-after')
assert state['mode']=='Normal' and a['tick']==before['tick']+10,(state,a)
assert not any(x['id']==timber['id'] for x in a['items']),a
haft=next(x for x in a['items'] if x['bp']=='FieldHaftComponent')
print('Made exact FieldHaftComponent',haft['id'],'from',timber['id'],'tick',v['tick'],'to',a['tick'],flush=True)
m.snap('02-haft-crafted')
keys('I','Tab')
m.snap('03-haft-in-inventory')
m.encode('shape-a-field-haft',video)
