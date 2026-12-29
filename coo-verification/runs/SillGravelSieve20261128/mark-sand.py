from caravan_helpers import *
from caravan_media import snap
s=call('bank-state','before-native-sand-mark')
assert s['deposit']['spent'] and (s['x'],s['y'])==(72,11),s
sand=next(i for i in s['stock'] if i['BlueprintName']=='SilverSand')
keys('I');p=call('pack-cursor')
for _ in range(7):
 if p['panel']==1:break
 keys('Tab');p=call('pack-cursor')
ids=[i for i,row in enumerate(p['rows']) if row['id']]
i=next(i for i in ids if p['rows'][i]['id']==sand['ID'])
d=ids.index(i)-ids.index(p['cursor'])
if d:keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
keys('Enter');v=call('pack-cursor','native-mark-choices')
idx=next(i for i,r in enumerate(v['actions']) if r['command'].startswith('MakeTrailMark|') and ('west' in r['display'].lower() or 'exit' in r['display'].lower()))
d=idx-v['popupCursor']
if d:keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
keys('Enter');back_out()
paid=call('bank-state','sand-mark-paid');print(paid['tick'],paid['hp'],paid['marks'],flush=True)
assert not any(i['ID']==sand['ID'] for i in paid['stock']) and len(paid['marks'])==1,paid
snap('07-sand-route-mark')
keep('SandMarkPaid')
