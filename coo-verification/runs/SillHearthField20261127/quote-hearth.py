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


fork('AtSeller')
try:
    state = record('earned-stock-sill')
    assert state['drams']==17 and state['zone']=='Overworld.10.10.0'
    open_shop('9872')
    if not call('trade-cursor')['deal']: keys('D')
    hearth=trade_select('CampHearth',False)
    assert hearth['ID']=='9886' and hearth['count']==1
    keys('Enter')
    quote=call('trade-cursor','owned-hearth-quote')
    print(quote['summary'],flush=True)
    snap('01-real-hearth-price')
    keys('O')
    refused=call('trade-cursor','sill-hearth-unaffordable')
    assert not refused['confirm'] and refused['drams']==state['drams']
    assert any(e['ID']==hearth['ID'] for e in refused['shop'])
    print(refused['status'],flush=True)
    snap('02-unaffordable-exact-hearth')
    normal()
    native=record('sill-hearth-refusal')
    assert native['tick']==state['tick'] and native['pack']==state['pack']
    take('Quoted', 'last-fork')
finally:
    leave('sill-hearth-price')
