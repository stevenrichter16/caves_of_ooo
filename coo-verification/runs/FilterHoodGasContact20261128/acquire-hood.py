from footing import *
s=call('groundwire-state','hood-before')
assert s['locker']['id']=='13278' and (s['x'],s['y'])==(61,7),s
hood=next(i for i in s['locker']['contents'] if i['bp']=='FilterHood')
assert hood['id']=='15125',hood
v=select_ground('UpArrow','hood-locker-world')
if any(row['Command']=='PickTarget:'+s['locker']['id'] for row in v['rows']):
    choose(v,'PickTarget:'+s['locker']['id'])
    v=call('world-actions','hood-locker-selection')
choose(v,'OpenContainer')
loot=call('pickup-state','hood-original-loot')
assert loot['container']==s['locker']['id']
index=next(i for i,row in enumerate(loot['items']) if row['ID']==hood['id'])
d=index-loot['cursor']
if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
keys('Enter')
back_out()
now=call('groundwire-state','hood-carried')
assert any(i['id']==hood['id'] for i in now['pack']),now
assert not any(i['id']==hood['id'] for i in now['equipped']),now
assert now['hp']==40 and now['tick']==s['tick']+10,now
print('Earned carried hood',hood['id'], 'from',now['locker']['id'],'at',now['tick'],flush=True)
keep('HoodCarried')
