from walk import walk
from route_walk import route_steps
from caravan_helpers import *
def at_merchant(m): return max(abs(m['merchantX']-m['x']),abs(m['merchantY']-m['y']))==1
m=call('provisioner','provisioner-arrival')
print(m,flush=True)
for attempt in range(12):
    if at_merchant(m): break
    g=call('grid')
    goals={(m['merchantX']-dx,m['merchantY']-dy) for dx,dy in moves}
    path=route_steps((m['x'],m['y']),goals,g['rows'])
    keys(*path[:4])
    m=call('provisioner')
    print(('approaching',attempt,m['x'],m['y'],m['merchantX'],m['merchantY']),flush=True)
m=call('provisioner','at-provisioner')
assert at_merchant(m) and m['stock'],m
delta=(m['merchantX']-m['x'],m['merchantY']-m['y'])
keys('C')
assert call('current')['mode']=='AwaitingTalkDirection'
keys(moves[delta])
view=call('world-actions','provisioner-actions')
if not any(row['Command']=='Chat' for row in view['rows']):
    choose(view,'PickTarget:'+m['id'])
    view=call('world-actions','provisioner-selected')
choose(view,'Chat')
reply("Let's trade.")
view=call('trade_oil','oil-stock')
assert view['open'] and view['panel']==0,view
chosen=next(r for r in view['rows'] if r['bp']=='LampOil' and r['id']=='7460')
d=chosen['i']-view['cursor']
if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
keys('Enter')
q=call('trade_oil','oil-purchase-quote')
assert q['confirm'] and q['cursor']==chosen['i'],q
keys('Enter')
now=call('stump-state','oil-ordinary-payment')
print('Oil',now['items'],'remaining',now['drams'],flush=True)
assert now['drams']<50 and any(x['id']=='7460' for x in now['items']),now
back_out()
keep('LiveIngredients')
