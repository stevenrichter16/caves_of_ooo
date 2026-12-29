from play_helpers import *
from caravan_helpers import choose,back_out
before=call('locker-state','fresh-locker')
after=json.loads((ROOT/'new-apron-worn.json').read_text())['data']['result']
fields=('zone','x','y','lx','ly','tick','hp','speed','strength','actor','acidResistance','weight','grip','penalty','items','carried','worn')
for k in fields:
    a,b=before[k],after[k]
    if k in ('items','carried','worn'): a,b=sorted(a,key=lambda e:e['ID']),sorted(b,key=lambda e:e['ID'])
    assert a==b,(k,a,b)
keys('C')
assert call('current')['mode']=='AwaitingTalkDirection'
keys('UpArrow')
v=call('world-actions','fresh-menu')
if any(r['Command']=='PickTarget:13286' for r in v['rows']):
    choose(v,'PickTarget:13286')
    v=call('world-actions','fresh-locker-menu')
choose(v,'Examine')
r=call('reader-full','fresh-reader')
assert any('Haul weight: 64 lb.' in d['Text'] for d in r['sections']),r
back_out()
assert call('locker-state')['tick']==before['tick']
print('Fresh Continue retained exact locker, cargo, apron, resistance and readout at',before['tick'],flush=True)
