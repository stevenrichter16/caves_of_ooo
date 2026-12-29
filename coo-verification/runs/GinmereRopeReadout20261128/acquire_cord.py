from route_walk import *
from caravan_helpers import use, reply
def stairs_up():
    now=call('rope-state')
    stair=next(a for a in now['stairs'] if a['BlueprintName']=='StairsUp')
    walk_to({(stair['x'],stair['y'])},'up-'+now['zone'].split('.')[-1])
    keys('LeftShift+Comma')
start=call('rope-state')
if start['zone']=='Overworld.2.7.2': stairs_up()
start=call('rope-state')
if start['zone']=='Overworld.2.7.1': stairs_up()
assert call('rope-state')['zone']=='Overworld.2.7.0'
keys('LeftShift+Comma')
world=call('rope-state','ginmere-atlas')
assert world['zone']=='WorldMap',world
keys('Numpad9','LeftShift+Period')
shop=call('rope-state','morrowfast-arrival')
assert shop['zone']=='Overworld.3.6.0',shop
m=call('vendor','existing-cord-vendor')
print(m,flush=True)
walk_to({(m['merchantX']-dx,m['merchantY']-dy) for dx,dy in moves},'orrit-contact')
m=call('vendor','orrit-at-contact')
use(m,'Chat')
reply("Let's trade.")
view=call('trade_cord','old-cord-stock')
assert view['open'] and view['panel']==0,view
chosen=next(r for r in view['rows'] if r['bp']=='KnotflaxCord')
d=chosen['i']-view['cursor']
if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
keys('Enter')
q=call('trade_cord','cord-purchase-quote')
assert q['confirm'] and q['cursor']==chosen['i'],q
keys('Enter')
now=call('rope-state','cord-ordinary-payment')
print('Acquired',now['cord'],'remaining',now['drams'],flush=True)
assert now['drams']<shop['drams'] and sum(c['count'] for c in now['cord'])>=2,now
back_out()
keep('PurchasedCord')
