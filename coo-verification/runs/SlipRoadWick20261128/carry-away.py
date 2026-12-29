from caravan_helpers import *
from caravan_media import snap
from walk import walk
s=call('road-state'); chosen='12905'; assert (s['x'],s['y'],s['tick'])==(48,11,3330) and any(t['ID']==chosen and t['light'] for t in s['nearby']),s
keys('G')
while (mode:=call('current')['mode'])!='Normal':
    assert mode=='AnnouncementOpen',mode
    keys('Escape')
s=call('road-state','picked-up-lit-wick-torch'); assert any(t['ID']==chosen and t['lit'] for t in s['torch']),s
keys('I')
p=call('pack-cursor')
for _ in range(7):
    if p['panel']==1:break
    keys('Tab');p=call('pack-cursor')
assert p['panel']==1,p
indexes=[j for j,e in enumerate(p['rows']) if e['id']]
index=next(j for j in indexes if p['rows'][j]['id']==chosen)
offset=indexes.index(index)-indexes.index(p['cursor'])
if offset: keys(*(['DownArrow' if offset>0 else 'UpArrow']*abs(offset)))
keys('Enter');menu=call('pack-cursor')
idx=next(j for j,row in enumerate(menu['actions']) if row['command']=='equip_auto')
offset=idx-menu['popupCursor']
if offset: keys(*(['DownArrow' if offset>0 else 'UpArrow']*abs(offset)))
keys('Enter')
if call('pack-cursor')['confirms']:keys('Enter')
back_out()
gear=call('road-state','held-lit-torch');assert any(t['ID']==chosen and t['lit'] and t['worn'] for t in gear['torch']),gear
walk(48,15,'beyond-the-road-lamps')
s=call('road-state','portable-road-light'); r=call('light-state','portable-road-light-level')
print({k:s[k] for k in ('x','y','tick','hp','torch')},r,flush=True)
assert any(t['ID']==chosen and t['lit'] and t['worn'] for t in s['torch']) and r['who']>r['AmbientLevel'],(s,r)
snap('04-carried-beyond-the-lamps')
