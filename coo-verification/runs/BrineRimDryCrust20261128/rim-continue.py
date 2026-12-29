from play_helpers import *
from caravan_helpers import choose
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
def open_rim():
    keys('C','DownArrow')
    view=call('world-actions')
    if any(row['Command']=='PickCell' for row in view['rows']):
        choose(view,'PickCell')
        view=call('world-actions')
    pick=next((row['Command'] for row in view['rows'] if row['Display']=='salt crust' and row['Command'].startswith('PickTarget:')),None)
    if pick:
        choose(view,pick)
        view=call('world-actions')
    return view
def state(label):
    v=call('rim-state',label)
    print(label, 'tick',v['tick'],'rain',v['rain'],'shock',v['shock'],'hp',v['hp'],'rim',[(r['y'],[(a['BlueprintName'],a['volume'],a['spent']) for a in r['actors']]) for r in v['rim'][2:]],flush=True)
    return v
def mark(label):
    v=state(label)
    cells=[a for r in v['rim'] for a in r['actors']]
    return v,next(a for a in cells if a['BlueprintName']=='SaltCrust'),next(a for a in cells if a['BlueprintName']=='BrinePool')
menu=call('world-actions')
pick=next(row['Command'] for row in menu['rows'] if row['Display']=='salt crust')
choose(menu,pick)
menu=call('world-actions')
(ROOT/'fair-rim-actions.json').write_text(json.dumps(menu,indent=2))
cmd=next(row['Command'] for row in menu['rows'] if row['Display']=='Scrape dry brine crust')
snap('02-dry-rim-and-action')
choose(menu,cmd)
after,rim,pool=mark('after-scrape')
assert after['tick']==2410 and rim['spent'] is True and pool['volume']==90
assert len([i for i in after['pack'] if i['BlueprintName']=='BrineCrust' and i['count']==1])==1
snap('03-spent-rim')
keys('I','Tab','Tab','Tab','Tab','P')
v=call('recipes-view','field-recipe-preview')
idx=next(i for i,r in enumerate(v['rows']) if r['command']=='PressProofing')
indices=[i for i,r in enumerate(v['rows']) if not r['header']]
delta=indices.index(idx)-indices.index(v['cursor'])
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
v=call('recipes-view','selected-proofing-recipe')
assert v['cursor']==idx and any('+35 shock resist' in l for l in v['labels']),v
snap('04-shock-proofing-recipe')
keys('Enter')
after,rim,pool=mark('after-press')
assert after['tick']==2420 and rim['spent'] is True and pool['volume']==90
assert not [i for i in after['pack'] if i['BlueprintName']=='BrineCrust']
flask=next(i for i in after['pack'] if i['ID']=='9873')
print('Flask',flask,'mode',call('current')['mode'],flush=True)
assert flask['volume']==1
