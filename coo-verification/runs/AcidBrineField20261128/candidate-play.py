from caravan_helpers import *
from caravan_media import snap
from walk import walk

def skim(direction, target, label, volume):
    before=call('material-state-exact',label+'-before')
    def pool(state):
        return next(row for row in state['context'] if row['ID']==target)
    assert pool(before)['volume']==volume and pool(before)['visible'], before
    keys('C',direction)
    view=call('world-actions',label+'-menu')
    row=next(row for row in view['rows'] if row['Command'].startswith('SkimSource|'+target+'|'))
    assert 'dagger' in row['Display'] and not row['IsDisabled'],row
    nav=view
    while nav['selected']!=row['Display']:
        titles=[entry['Display'] for entry in nav['rows']]
        forward=titles.index(nav['selected'])<titles.index(row['Display'])
        keys('DownArrow' if forward else 'UpArrow')
        nav=call('world-actions')
    snap(label+'-menu')
    keys('Enter')
    after=call('material-state-exact',label+'-after')
    assert after['tick']==before['tick']+10 and after['hp']==before['hp'],(before['tick'],after['tick'],before['hp'],after['hp'])
    assert pool(after)['volume']==volume
    name='AcidCrust' if label=='01-mire' else 'BrineCrust'
    item=next(row for row in after['items'] if row['BlueprintName']==name)
    assert item['n']==1 and item['p'],item
    stocks=[row for row in after['context'] if row['catchLeft'] is not None]
    print(label,item,[(row['ID'],row['catchLeft'],row['capacity']) for row in stocks],flush=True)
    return item

s=call('material-state-exact','candidate-before')
assert s['tick']==6590 and (s['x'],s['y'])==(14,11) and any(row['ID']=='2703' and row['cut'] for row in s['gear']),s
acid=skim('DownArrow','11339','01-mire',60)
walk(33,19,'dry-brine-approach')
full=call('material-state-exact')
vol=next(row['volume'] for row in full['context'] if row['ID']=='12544')
assert vol>0
brine=skim('B','12544','02-brine',vol)
keys('I')
for _ in range(7):
    if (view:=call('brewing-view'))['panel']==4: break
    keys('Tab')
assert view['panel']==4,view
keys('B')
for material in (acid,brine):
    view=call('brewing-view')
    assert view['subtab']=='Brew'
    indexes=[i for i,row in enumerate(view['rows']) if row['id']]
    target=next(i for i in indexes if view['rows'][i]['id']==material['ID'])
    steps=indexes.index(target)-indexes.index(view['cursor'])
    if steps: keys(*(['DownArrow' if steps>0 else 'UpArrow']*abs(steps)))
    assert call('brewing-view')['cursor']==target
    keys('Space')
preview=call('brewing-view','03-both-reagents-preview')
print('Brew preview',preview['labels'],flush=True)
assert any('acidic & electrified tonic' in label.lower() for label in preview['labels']),preview
snap('03-both-reagents-preview')
keys('Enter')
paid=call('material-state-exact','04-brew-paid')
brew=next(i for i in paid['items'] if i['brew'] and 'Acidic:' in i['brew'] and 'Electrified:' in i['brew'])
assert not any(i['ID'] in (acid['ID'],brine['ID']) for i in paid['items']),paid
print('Paid',brew,paid['tick'],paid['hp'],flush=True)
back_out()
keep('GalvanicBrew')
