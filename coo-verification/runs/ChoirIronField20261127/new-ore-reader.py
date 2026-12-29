from ore_reader import *
start('start-ore')
a=current('new-guide-away',x=39,y=11,tick=7300,hp=42)
inventory_search('choir')
keys('F1')
r=call('reader-full','ore-reader-away')
flat=' '.join(line['Text'] for line in r['sections'])
assert r['blueprint']=='ChoirIron' and '+6' in flat and 'Fungal' in flat and 'usable forge' in flat and 'Right now you can:' not in flat,r
print(r,flush=True)
close_inventory()
current('new-guide-away-closed',x=39,y=11,tick=a['tick'])
call('stop','away-guide-cleanup')
