from caravan_helpers import *
s=call('current','brine-crust-start')
assert s['zone']=='Overworld.10.10.0' and (s['x'],s['y'])==(38,11) and s['hp']==40,s
assert any(e['id']=='12616' for e in s['contents']),s
keys('G')
keys('I')
p=call('brewing-view','pack-after-pickup')
assert any(i['id']=='12616' for i in p['items']),p['items']
for _ in range(7):
    if p['panel']==4: break
    keys('Tab')
    p=call('brewing-view')
assert p['panel']==4,p
keys('B')
p=call('brewing-view','brew-before')
assert p['subtab']=='Brew',p
visible=[i for i,o in enumerate(p['rows']) if o['id']]
i=next(i for i in visible if p['rows'][i]['id']=='12616')
d=visible.index(i)-visible.index(p['cursor'])
if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
keys('Space')
preview=call('brewing-view','brew-selected-crust')
assert preview['cursor']==i,preview
print('Brew preview',[x for x in preview['labels'] if 'electr' in x.lower()],flush=True)
assert any('electr' in x.lower() for x in preview['labels']),preview
keys('Enter')
paid=call('brewing-view','brew-paid')
tonics=[i for i in paid['items'] if 'electrified tonic' in i['name'].lower()]
assert len(tonics)==1 and not any(i['id']=='12616' for i in paid['items']),paid
print('Earned tonic',tonics,flush=True)
back_out()
keep('CrustBrewed')
keys('LeftShift+Comma')
atlas=call('current','sill-atlas')
assert atlas['zone']=='WorldMap' and (atlas['x'],atlas['y'])==(10,10),atlas
keys(*(['Numpad9']*3+['RightArrow']*4))
atlas=call('current','peat-atlas')
assert (atlas['x'],atlas['y'])==(17,7),atlas
keys('LeftShift+Period')
start=call('current','peat-arrival')
assert start['zone']=='Overworld.17.7.0',start
print('Peat Works',tuple(start[k] for k in ('x','y','tick','hp')),flush=True)
