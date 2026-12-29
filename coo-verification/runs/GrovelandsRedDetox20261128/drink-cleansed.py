from caravan_helpers import back_out, call, keep, keys
from caravan_media import snap

before = call('detox-state','healing-before')
tonic = next(item for item in before['items'] if item['bp']=='BrewedTonic' and item['healing']=='2d4')
assert before['hp']==38 and before['zone']=='Overworld.10.10.0',before['hp']
keys('I')
for _ in range(7):
    view=call('pack-cursor')
    if view['panel']==1: break
    keys('Tab')
assert view['panel']==1
items=[i for i, row in enumerate(view['rows']) if row['id']]
target=next(i for i in items if view['rows'][i]['id']==tonic['id'])
delta=items.index(target)-items.index(view['cursor'])
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
keys('Enter')
popup=call('pack-cursor','drink-exact-cleansed-tonic')
index=next(i for i,row in enumerate(popup['actions']) if row['command']=='ApplyTonic')
delta=index-popup['popupCursor']
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
keys('Enter')
back_out()
after=call('detox-state','healing-after')
assert after['hp']==40 and after['tick']==before['tick']+10,after
assert all(item['id']!=tonic['id'] for item in after['items']),after['items']
assert [i for i in after['items'] if i['bp']=='GroveRed']==[i for i in before['items'] if i['bp']=='GroveRed']
snap('05-drank-cleansed-tonic')
keep('CleansedConsumed')
print(f"Drank exact {tonic['id']} at {after['tick']}, HP {before['hp']} → {after['hp']}",flush=True)
