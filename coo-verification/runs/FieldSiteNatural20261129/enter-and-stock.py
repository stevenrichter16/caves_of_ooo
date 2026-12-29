from play_helpers import *
from caravan_helpers import choose, back_out
import shutil

def receipt(label):
    state=call('site-state',label)
    print(label,{k:state[k] for k in ('x','y','tick','hp','stock','attackActor','attempted')},flush=True)
    return state

def snap(label):
    call('capture');time.sleep(.5)
    shutil.copyfile(ROOT/'screens/current.png',ROOT/f'screens/{label}.png')

for _ in range(32):
    try:
        status=call('runtime-parts-ready')
        if status['loaded'] and not status['compiling']: break
    except RuntimeError: pass
    time.sleep(.3)
else: raise RuntimeError('Encounter assembly not loaded')
call('fork-local','fork-receipt')
await_ready(lambda x:x['playing'] and x['owned'],55)
for action in ('focus','input-playtest','setup','enable-owned-keyboard'): call(action)
if not call('boot-state')['boot'] and not call('runtime-ready').get('player'):
    call('recover-bootstrap','recovered-title'); assert call('boot-state')['boot']
keys('C')
await_ready(lambda x:x.get('zone')=='Overworld.2.5.0',55)
original=receipt('original-guard')
assert original['tick']==9080 and original['hp']==15 and original['stock']==[] and original['defense']=='71585'
keys('RightArrow','U'); stance=receipt('dry-trap-stance')
assert (stance['x'],stance['y'])==(46,13) and stance['hp']>0,stance
keys('C','Y'); menu=call('world-actions','fish-trap-menu')
choose(menu,'TakeTrapFish'); caught=receipt('ordinary-fish-catch')
assert caught['hp']>0 and sum(item['count'] for item in caught['pack'] if item['BlueprintName']=='LakePerch')>0

keys('I')
view=call('pack-cursor')
for _ in range(5):
    if view['panel']==1: break
    keys('Tab'); view=call('pack-cursor')
assert view['panel']==1
keys('Slash','P','E','R','C','H','Enter')
view=call('pack-cursor')
assert view['rows'][view['cursor']]['bp']=='LakePerch'
keys('Enter'); menu=call('pack-cursor','fish-deposit-menu')
target=next(i for i,row in enumerate(menu['actions']) if row['command']=='put_container' and row['display']=='Put in camp box')
delta=target-menu['popupCursor']
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
keys('Enter'); back_out()
stock=receipt('ordinary-stocked-box')
assert stock['attackActor'] is None and not stock['attempted'] and stock['boxHP']==14
assert stock['stock']==[{'ID':row['ID'],'BlueprintName':'LakePerch','count':row['count']} for row in caught['pack'] if row['BlueprintName']=='LakePerch']
keys('C','LeftArrow'); menu=call('world-actions','stocked-box-actions')
snap('01-stocked-box')
back_out(); keys('F5'); time.sleep(.5)
subprocess.run([sys.executable,'archive.py','Stocked','fork-receipt.json','50e670c30b6d48feb82756df64bd1cbc'],check=True,capture_output=True)
