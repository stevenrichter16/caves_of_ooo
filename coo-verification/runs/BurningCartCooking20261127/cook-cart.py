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

fork('AtCart')
try:
    s=state('ready-for-ordinary-ignition')
    assert cart(s)['visible'] and cart(s)['flameTurns'] is None
    assert any(e['ID']=='9881' for e in s['pack']),s
    pack_menu('torch')
    popup=call('action-popup','bought-torch-menu')
    assert any('equip' in a.lower() for a in popup['actions']),popup
    select_item('Command=equip_manual')
    pick=call('body-picker','torch-hand-choices')
    if pick:
        chosen=next((i for i,p in enumerate(pick['slots']) if p['held'] is None),pick['cursor'])
        if chosen!=pick['cursor']:
            batch('DownArrow' if chosen>pick['cursor'] else 'UpArrow', abs(chosen-pick['cursor']))
        keys('Enter')
    if call('action-popup')['displace']:
        keys('Enter')
    normal()
    torch=state('equipped-earned-torch')
    assert any(e['BlueprintName']=='Torch' and e['equipped']==torch['actor'] and e['light'] for e in torch['equipped']),torch
    m=aimed_cart('normal-cart-menu')
    if not any(r['Command'].startswith('TouchTorch|') and cartid in r['Command'] for r in m['rows']):
        raise RuntimeError(m)
    select_world(lambda r:r['Command'].startswith('TouchTorch|') and cartid in r['Command'])
    lit=state('ordinary-cart-ignition')
    assert cart(lit)['flameTurns']>0 and lit['hp']>0 and cart(lit)['fuel'] is None
    snap('01-burning-overturned-cart')
    take('LitBeforeCook','last-fork')
    a=pack_menu('raw')
    assert a['subject']=='9881',a
    quote=call('action-popup','pack-cook-preview')
    assert any('CookAt|' in row and cartid in row and 'overturned cart' in row for row in quote['actions']),quote
    snap('02-pack-cooking-preview')
    normal()
    m=aimed_cart('world-cook-preview')
    overrides=[r for r in m['rows'] if r['Command'].startswith('CookAt|') and cartid in r['Command']]
    assert len(overrides)==1,m
    snap('03-world-cooking-preview')
    select_world(lambda r:r['Command']==overrides[0]['Command'])
    result=state('just-cooked-over-cart')
    assert result['tick']==lit['tick']+10 and not any(e['ID']=='9881' for e in result['pack']),result
    assert len([e for e in result['pack'] if e['BlueprintName']=='CookedMeat' and e['count']==1])==1,result
    assert any('You cook' in line and 'overturned cart' in line for line in result['log']),result
    snap('04-cooked-over-the-cart')
    take('Cooked','last-fork')
finally:
    leave('cart-live')

fork('Cooked')
try:
    fresh=state('cooked-fresh-continue')
    assert all(result[k]==fresh[k] for k in ('zone','x','y','tick','hp','drams','pack','carts')),fresh
finally:
    leave('cart-cooked-fresh')

fork('LitBeforeCook')
try:
    same=state('burning-fresh-continue')
    assert all(lit[k]==same[k] for k in ('zone','x','y','tick','hp','drams','pack','carts')),same
    for n in range(6):
        if cart(same)['flameTurns'] is None:
            break
        keys('Period')
        same=state('waiting-for-burn-'+str(n))
    assert cart(same)['flameTurns'] is None, same
    a=pack_menu('raw')
    assert a['subject']=='9881'
    assert any('DisabledCode=no_fire' in row for row in a['actions']),a
    snap('05-cooking-ends-with-flame')
    select_item('cook this stack beside a fire')
    refused=state('cold-cart-refused')
    assert refused['tick']==same['tick'] and refused['pack']==same['pack']
finally:
    leave('cart-expired-fresh')
