from ore_reader import *
start('start-forge')
a=current('new-guide-forge',x=56,y=6,tick=7510,hp=42)
s=call('census','pre-infusion')
assert s['atForge'] and any(e['ID']=='2703' for e in s['inPack']),s
inventory_search('choir')
keys('F1')
r=call('reader-full','ore-reader-at-forge')
flat=' '.join(line['Text'] for line in r['sections'])
assert r['blueprint']=='ChoirIron' and '+6' in flat and 'Right now you can: infuse dagger' in flat,r
print(r,flush=True)
call('capture-guide')
keys('Escape')
keys('Enter')
r=call('inventory-state','infuse-menu')
assert r['actions'] is not None,r
idx=next(i for i,v in enumerate(r['actions']) if 'Command=InfuseMineral|2703 ' in v)
keys(chr(ord('A')+idx))
close_inventory()
a=current('infused',x=56,y=6,tick=7520,hp=42)
s=call('census','infused-pack')
assert [e['count'] for e in s['inPack'] if e['BlueprintName']=='ChoirIron']==[1],s
assert any(e['ID']=='2703' and 'choir-iron' in e['name'] for e in s['inPack']),s
call('capture-done')
keys('F5')
archive('InfusedDag','start-forge-receipt')
