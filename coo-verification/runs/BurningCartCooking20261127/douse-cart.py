from branch_flow import *

def state(label):
    s=call('snapshot',label)
    print(label,s['zone'],(s['x'],s['y']),s['tick'],s['hp'],[(c['ID'],c['heat'],c['health'],c['flameTurns']) for c in s['carts']],flush=True)
    return s

def pack_menu(query):
    keys('I')
    if call('action-popup')['panel']==0: keys('Tab')
    if call('action-popup')['query']!=query:
        keys('Slash',*list(query.upper()),'Enter')
    keys('Enter')
    return call('action-popup')

def aimed_cart(label):
    route=json.loads((ROOT/'direction.json').read_text())
    keys('C',route['key'])
    m=call('world-actions',label)
    if any(r['Command'].startswith('PickTarget') and route['cart'] in r['Command'] for r in m['rows']):
        select_world(lambda r:r['Command'].startswith('PickTarget') and route['cart'] in r['Command'])
        m=call('world-actions',label+'-cart')
    return m

route=json.loads((ROOT/'direction.json').read_text())
cartid=route['cart']
def cart(s):
    return next(e for e in s['carts'] if e['ID']==cartid)


lit = json.loads((ROOT/'ordinary-cart-ignition.json').read_text())['data']['result']
fork('LitBeforeCook')
try:
    same=state('lit-branch-rechecked')
    assert all(lit[k]==same[k] for k in ('zone','x','y','tick','hp','drams','pack','carts')),same
    m=aimed_cart('douse-cart-preview')
    row=next(r for r in m['rows'] if r['Command'].startswith('DouseWorld|') and cartid in r['Command'])
    select_world(lambda r:r['Command']==row['Command'])
    cooled=state('doused-cart')
    assert cooled['tick']==same['tick']+10 and cart(cooled)['flameTurns'] is None,cooled
    assert any(e['ID']=='9881' for e in cooled['pack']),cooled
    a=pack_menu('raw')
    assert a['subject']=='9881' and any('DisabledCode=no_fire' in row for row in a['actions']),a
    call('action-popup','doused-cook-menu')
    snap('05-cooking-ends-with-flame')
    select_item('cook this stack beside a fire')
    refused=state('cold-cart-refused')
    assert refused['tick']==cooled['tick'] and refused['pack']==cooled['pack']
    normal()
    take('DousedRefusal','last-fork')
finally:
    leave('cart-doused-final')
