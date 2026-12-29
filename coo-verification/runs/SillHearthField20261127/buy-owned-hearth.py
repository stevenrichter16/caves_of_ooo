
from earned_flow import *
import importlib.util
import re
spec = importlib.util.spec_from_file_location('fund_routes', str(ROOT/'fund-hearth.py'))
routes=importlib.util.module_from_spec(spec)
spec.loader.exec_module(routes)

def trade_open(identity,label):
    routes.talk(identity,label)
    routes.choose("[Let's trade.]", label+'-trade')
    assert call('current')['mode']=='TradeOpen'
    if not call('trade-cursor')['deal']: keys('D')

def price(summary):
    pay=re.search(r'You pay (\d+) drams', summary)
    if pay: return int(pay[1])
    gain=re.search(r'You receive (\d+) drams',summary)
    if gain: return -int(gain[1])
    if 'balance' in summary.lower() or 'even' in summary.lower(): return 0
    raise RuntimeError(('Unrecognized price',summary))

def approve():
    keys('O')
    assert call('trade-cursor')['confirm']
    keys('Y')
    normal()

def offer(blueprint, player=False, count=1):
    item=trade_select(blueprint,player)
    keys(*(['Enter']*count))
    return item

before=state('cinderhold-funded-start')
assert before['drams']==105
trade_open('15178','cinderhold-timber-seller')
timber=offer('SalvagedTimber')
quote=call('trade-cursor','quoted-one-timber')
if price(quote['summary'])>3:
    offer('DriedMeat',True)
    quote=call('trade-cursor','timber-with-one-ration')
    if price(quote['summary'])>3:
        keys('Enter')
        quote=call('trade-cursor','timber-with-two-rations')
    if price(quote['summary'])>3:
        offer('EmberwheatSeed',True)
        quote=call('trade-cursor','timber-with-seed-balance')
assert price(quote['summary'])<=3,quote
print('timber',quote['summary'],flush=True)
approve()
fueled=state('paid-timber')
assert fueled['drams']>=102 and any(e['ID']==timber['ID'] or e['BlueprintName']=='SalvagedTimber' for e in fueled['pack'])
take('PaidTimber','last-fork')
travel_map(32,9,'west-morrowfast-kindling')
s=state('reached-kindling-basket')
assert s['zone']=='Overworld.2.6.0'
menu=aim('7132','moss-basket')
assert any(a['Command']=='OpenContainer' for a in menu['rows']),menu
select_world(lambda a:a['Command']=='OpenContainer')
m=call('pickup','basket-loot')
i=next(n for n,e in enumerate(m['items']) if e['ID']=='7133')
assert m['open']
if i!=m['cursor']:
    batch('DownArrow' if i>m['cursor'] else 'UpArrow',abs(i-m['cursor']))
keys('Enter')
normal()
moss=state('looted-exact-fire-moss')
assert any(e['ID']=='7133' and e['BlueprintName']=='FireMoss' for e in moss['pack']),moss
take('FuelAndKindling','last-fork')
travel_map(40,13,'sill-with-earned-budget')
before=state('sill-return-earned-budget')
assert before['zone']=='Overworld.10.10.0' and before['drams']>=102
trade_open('9872','owned-hearth-purchase')
hearth=offer('CampHearth')
assert hearth['ID']=='9886',hearth
checkout=call('trade-cursor','earned-hearth-payment')
assert price(checkout['summary'])<=before['drams'] and price(checkout['summary'])>0
snap('03-earned-hearth-purchase')
approve()
bought=state('bought-the-exact-hearth')
assert bought['drams']==before['drams']-price(checkout['summary'])
assert any(e['ID']=='9886' and e['holder']==bought['actor'] for e in bought['pack']),bought
assert not any(e['ID']=='9886' for m in bought['targets'] if m['ID']=='9872' for e in (m['stock'] or []))
take('PurchasedHearth','last-fork')
