from play_helpers import *
from caravan_helpers import choose, keep
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
def open_rim(direction):
    keys('C',direction)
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
before,rim,pool=mark('rain-arrival')
assert before['rain'] and before['tick']==2390 and rim['spent'] is False and pool['volume']==90
snap('01-wet-rim')
menu=open_rim('DownArrow')
(ROOT/'wet-menu.json').write_text(json.dumps(menu,indent=2))
assert not any(row['Display']=='Scrape dry brine crust' for row in menu['rows']),menu
choose(menu,'Examine')
wet_reader=call('reader-full','wet-reader')
assert any('dark streak follows the rim' in str(line) for line in wet_reader['lines']),wet_reader
snap('01-wet-rim-reader')
for _ in range(4):
    if call('current')['mode']=='Normal': break
    keys('Escape')
assert call('current')['mode']=='Normal'
keys('RightArrow','DownArrow')
after,rim,pool=mark('fair-after-wait')
assert not after['rain'] and after['tick']==2410 and after['position']==[41,14] and rim['spent'] is False and pool['volume']==90
menu=open_rim('LeftArrow')
(ROOT/'fair-menu.json').write_text(json.dumps(menu,indent=2))
cmd=next(row['Command'] for row in menu['rows'] if row['Display']=='Scrape dry brine crust')
snap('02-dry-rim-and-action')
choose(menu,cmd)
after,rim,pool=mark('after-scrape')
assert after['tick']==2420 and rim['spent'] is True and pool['volume']==90
assert len([i for i in after['pack'] if i['BlueprintName']=='BrineCrust' and i['count']==1])==1
snap('03-spent-rim')
keep('ScrapedAtRim')
keys('LeftShift+Comma')
atlas=call('current-travel','return-to-atlas')
assert atlas['zone']=='WorldMap' and (atlas['worldX'],atlas['worldY'])==(17,13),atlas
keys('Numpad7','Numpad7','Numpad7','LeftArrow','LeftArrow','LeftArrow','LeftArrow')
atlas=call('current-travel','back-at-sill-atlas')
assert (atlas['worldX'],atlas['worldY'])==(10,10),atlas
keys('LeftShift+Period')
sill,rim,pool=mark('sill-before-press')
assert sill['zone']=='Overworld.10.10.0' and sill['hp']==40 and rim['spent'] is True and pool['volume']==90,sill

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
assert after['tick']==sill['tick']+10 and rim['spent'] is True and pool['volume']==90
assert not [i for i in after['pack'] if i['BlueprintName']=='BrineCrust']
flask=next(i for i in after['pack'] if i['ID']=='9873')
print('Flask',flask,'mode',call('current')['mode'],flush=True)
assert flask['volume']==1
