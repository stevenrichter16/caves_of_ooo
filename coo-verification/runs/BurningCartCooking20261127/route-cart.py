from branch_flow import *
import sys

def record(label):
    s = call('snapshot', label)
    print(label, s['zone'], (s['x'], s['y']), s['tick'], s['drams'], s['hp'], s['carts'], flush=True)
    return s

def open_shop(identity):
    if "--here" in sys.argv:
        status=call('objects')
        contact=next(e for e in status['relevant'] if e['ID']==identity)
        dx,dy=contact['x']-status['x'],contact['y']-status['y']
        key=next(k for x,y,k in DIRECTIONS if (dx,dy)==(x,y))
        keys('C',key)
        offered=call('world-actions','precise-sill-cell')
        if not any('chat' in r['Display'].lower() for r in offered['rows']):
            if any(r['Command']=='PickCell' for r in offered['rows']):
                select_world(lambda r:r['Command']=='PickCell')
            select_world(lambda r:identity in r['Command'] and 'Yevven' in r['Display'])
    else:
        target_actor(identity, 'sill-provisioner')
    select_world(lambda row: 'chat' in row['Display'].lower())
    for index in range(4):
        if call('current')['mode'] == 'TradeOpen':
            return
        dialogue = call('dialogue', 'trade-dialogue-' + str(index))
        choice = dialogue['choices'].index("[Let's trade.]")
        if dialogue['cursor'] != choice:
            d = choice - dialogue['cursor']
            batch('DownArrow' if d > 0 else 'UpArrow', abs(d))
        keys('Enter')
    assert call('current')['mode'] == 'TradeOpen'

if '--bought' in sys.argv:
    fork('Bought')
    record('bought-continue')
else:
    if '--here' not in sys.argv: fork('AtSill')
    sill = record('ordinary-sill-resume')
    assert sill['zone']=='Overworld.10.10.0' and sill['drams']==31 and sill['hp']==40, sill
    open_shop('9872')
    if not call('trade-cursor')['deal']:
        keys('D')
    meat = trade_select('RawMeat', False)
    assert meat['ID']=='9881' and meat['count']==1, meat
    keys('Enter')
    torch = trade_select('Torch', False)
    assert torch['ID']=='9882' and torch['count']==2, torch
    keys('Enter')
    quote = call('trade-cursor', 'paid-torch-and-meat-quote')
    print('quote', quote['summary'], flush=True)
    keys('O')
    assert call('trade-cursor')['confirm']
    keys('Y')
    normal()
    paid = record('paid-food-and-torch')
    assert paid['drams'] < sill['drams'], paid
    assert any(e['BlueprintName']=='RawMeat' and e['ID']==meat['ID'] and e['count']==1 for e in paid['pack']), paid
    assert len([e for e in paid['pack'] if e['BlueprintName']=='Torch' and e['count']==1 and e['light']])==1, paid
    take('Bought', 'last-fork')
travel_map(40, 14, 'south-of-sill')
saved = record('south-wild-generated')
assert saved['zone']=='Overworld.10.11.0' and len(saved['carts'])>=1, saved
cart = saved['carts'][0]
g = call('grid')
x,y = cart['x'],cart['y']
near = [(x-dx,y-dy,key) for dx,dy,key in DIRECTIONS
        if 0<=x-dx<len(g['rows'][0]) and 0<=y-dy<len(g['rows'])
        and g['rows'][y-dy][x-dx] not in '#!VF~']
near.sort(key=lambda p:max(abs(saved['x']-p[0]),abs(saved['y']-p[1])))
for x,y,key in near:
    try:
        walk(x,y,'walk-to-cart')
        break
    except RuntimeError as error:
        print(error,flush=True)
else:
    raise RuntimeError('No normal route beside cart')
s = record('arrived-beside-cart')
assert s['x']==x and s['y']==y and s['carts'][0]['visible'],s
(ROOT/'direction.json').write_text(json.dumps({'key':key,'cart':cart['ID']}))
take('AtCart', 'last-fork')
