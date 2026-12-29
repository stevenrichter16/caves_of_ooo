from play_helpers import *
from caravan_helpers import back_out, choose
from routes import current
from walk import walk, DIRECTIONS
import shutil

moves = {(x, y): key for x, y, key in DIRECTIONS}

def snap(label):
    call('capture')
    time.sleep(.5)
    shutil.copyfile(ROOT/'screens/current.png', ROOT/f'screens/{label}.png')

def delta(cursor, target):
    if cursor != target:
        keys(*(['DownArrow' if cursor < target else 'UpArrow'] * abs(cursor-target)))

def merchant():
    for attempt in range(5):
        view = call('shop-state')
        vendor = next(e for e in view['merchants'] if 'Orrit' in e['name'])
        bearing = (vendor['X']-view['X'], vendor['Y']-view['Y'])
        if bearing in moves: break
        stop = min(vendor['stops'], key=lambda s: max(abs(s['X']-view['X']),abs(s['Y']-view['Y'])))
        walk(stop['X'], stop['Y'], f'approach-orrit-{attempt}')
    else: raise RuntimeError('Orrit kept moving')
    keys('C', moves[bearing])
    rows = call('world-actions', 'orrit-menu')
    if not any(r['Command']=='Chat' for r in rows['rows']):
        choice = 'PickTarget:'+vendor['ID']
        if not any(r['Command']==choice for r in rows['rows']):
            choose(rows,'PickCell'); rows=call('world-actions')
        choose(rows,choice); rows=call('world-actions')
    choose(rows,'Chat')
    dialogue=call('dialogue','orrit-dialogue')
    choice=next(i for i,s in enumerate(dialogue['choices']) if 'trade' in s.lower())
    keys('abcdefghilmnopqrstuvwxyz'[choice].upper())
    return vendor

before=call('guard-state','before-wood-purchase')
assert not any(r['BlueprintName']=='SalvagedTimber' for r in before['pack'])
vendor=merchant()
shop=call('shop-panel','orrit-wood-stock')
assert shop['sourceId']==vendor['ID']
keys('D')
deal=call('deal-state')
lot=next(row for row in deal['leftRows'] if row['BlueprintName']=='SalvagedTimber')
assert lot['units']>=3
delta(deal['left'],lot['index']); keys('RightArrow','RightArrow','RightArrow')
keys('Tab')
for exchange in ('Tepuibone','GroveRed'):
    deal=call('deal-state')
    row=next((r for r in deal['rightRows'] if r['BlueprintName']==exchange),None)
    if row:
        delta(deal['right'],row['index']); keys('RightArrow')
deal=call('deal-state','timber-barter-offer')
print('three-timber offer',deal['balance'],flush=True)
assert next(r for r in deal['leftRows'] if r['BlueprintName']=='SalvagedTimber')['selected']==3
keys('O')
confirmation=call('deal-state','timber-barter-confirmation')
assert confirmation['confirms'],confirmation
snap('01-timber-barter')
keys('Enter'); back_out()
paid=call('guard-state','paid-for-timber')
assert sum(r['count'] for r in paid['pack'] if r['BlueprintName']=='SalvagedTimber')==3
assert paid['drams']<before['drams']
keys('I','Tab','Tab','Tab','Tab')
view=call('recipes-view')
assert view['panel']==4,view['panel']
if view['subtab']!='Forge': keys('F')
keys('P')
view=call('recipes-view')
targets=[i for i,row in enumerate(view['rows']) if not row['header']]
i=next(i for i in targets if view['rows'][i]['name']=='make_camp_guard')
delta(targets.index(view['cursor']),targets.index(i))
preview=call('recipes-view','guard-recipe')
assert preview['cursor']==i and not preview['rows'][i]['disabled']
snap('02-camp-guard-recipe')
keys('Enter'); back_out()
made=call('guard-state','guard-crafted')
assert not any(r['BlueprintName']=='SalvagedTimber' for r in made['pack'])
guard=next(r for r in made['pack'] if r['BlueprintName']=='CampGuard')
assert guard['count']==1
print('crafted',guard['ID'],made['tick'],made['hp'],flush=True)
keys('F5')
time.sleep(.5)
subprocess.run([sys.executable,'archive.py','GuardMade','fork-receipt.json','50e670c30b6d48feb82756df64bd1cbc'],check=True,capture_output=True)
