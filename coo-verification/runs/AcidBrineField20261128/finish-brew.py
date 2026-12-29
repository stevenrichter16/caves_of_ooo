from caravan_helpers import *
from caravan_media import snap
acid={'ID':'23319'}
brine={'ID':'23321'}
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
