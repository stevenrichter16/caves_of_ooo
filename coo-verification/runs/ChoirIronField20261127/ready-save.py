from routes import *
g=call('gear','before-unequip')
assert g['panel']==0
target=next(slot['index'] for slot in g['slots'] if slot['id']=='2703')
if g['cursor']!=target: batch('DownArrow' if g['cursor']<target else 'UpArrow',abs(g['cursor']-target))
g=call('gear','selected-dagger')
assert g['slots'][g['cursor']]['id']=='2703',g
keys('E')
keys('Escape')
a=current('dagger-in-pack',x=56,y=6,mode='Normal')
s=call('census','unmodified-ready-pack')
assert s['atForge'] and any(e['ID']=='2703' for e in s['inPack']),s
keys('F5')
archive('ForgeReady','start-rested-receipt')
call('stop','old-play-cleanup')
