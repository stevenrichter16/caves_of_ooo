from footing import *
item,label=sys.argv[1:]
back_out()
before=call('brace-combat-state',label+'-before')
keys('I')
p=call('pack-cursor')
for _ in range(7):
    if p['panel']==1: break
    keys('Tab')
    p=call('pack-cursor')
assert p['panel']==1,p
items=[i for i,o in enumerate(p['rows']) if o['id']]
j=next(j for j in items if p['rows'][j]['id']==item)
d=items.index(j)-items.index(p['cursor'])
if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
keys('Enter')
menu=call('pack-cursor',label+'-item-actions')
pos=next(i for i,r in enumerate(menu['actions']) if r['command']=='examine_item')
d=pos-menu['popupCursor']
if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
keys('Enter')
reader=call('reader-full',label+'-reader')
assert reader['open'],reader
print(reader['title'],[q['Text'] for q in reader['sections'] if 'brace' in q['Text'].lower() or 'plant feet' in q['Text'].lower()],flush=True)
if label.startswith('new'):
    expected='solid wall or stone outcrop' if item=='31019' else 'Plant feet'
    assert any(expected in q['Text'] for q in reader['sections']),reader
    snap(label)
back_out()
assert call('brace-combat-state',label+'-without-turn')==before,before
