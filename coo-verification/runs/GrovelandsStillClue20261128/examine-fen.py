from play_helpers import *
from caravan_helpers import choose
from caravan_media import snap

label=sys.argv[1]
start=call('runtime-ready')
assert not start['playing'] and not start['compiling'] and start['root'] is None, start
call('fork-local',label+'-fork')
await_ready(lambda s:s['playing'] and s['owned'] and not s['compiling'],50)
call('focus')
call('setup')
call('input-playtest')
assert call('boot-state')['boot']
keys('C')
await_ready(lambda s:s['playing'] and s['player'] is not None and s['zone'] is not None,35)
start=call('detox-state',label+'-start')
assert (start['zone'],start['x'],start['y'],start['tick'])==('Overworld.0.8.0',40,12,4020),start
keys('DownArrow','DownArrow','DownArrow')
before=call('detox-state',label+'-before')
assert (before['x'],before['y'],before['tick'],before['hp'])==(40,15,4050,38),before
assert any(e['ID']=='51714' and (e['x'],e['y'],e['visible'],e['spent'])==(41,15,True,False) for e in before['focus'])
keys('C','RightArrow')
menu=call('world-actions',label+'-menu')
if not any(row['Command']=='Harvest' for row in menu['rows']):
    if any(row['Command']=='PickCell' for row in menu['rows']):
        choose(menu,'PickCell')
        menu=call('world-actions')
    choose(menu,'PickTarget:51714')
    menu=call('world-actions',label+'-target')
match=next(row['Command'] for row in menu['rows'] if row['Command'].lower()=='examine')
choose(menu,match)
reader=call('reader-full',label+'-reader')
assert reader['open'] and reader['blueprint']=='GroveRedGrowth',reader
content=' '.join(se['Text'] or '' for se in reader['sections'])
assert 'The sign says eat nothing red' in content,reader
cue='At an alchemy still, cleanse one harvested grove-red into pulp. Brew the pulp by itself for a mending tonic.'
assert (cue in content)==(label=='after'),reader
snap(label+'-fen-reader')
keys('Escape')
after=call('detox-state',label+'-after')
assert all(after[k]==before[k] for k in ('zone','x','y','tick','hp','focus','items')), (before,after)
print(label,reader['title'],[(part['Heading'],part['Text']) for part in reader['sections']],flush=True)
