from play_helpers import *
from caravan_helpers import choose, back_out
import shutil

s=call('runtime-ready')
assert s['playing'] and s['owned'],s
wait_for_keys()
assert call('stop')
await_ready(lambda v:not v['playing'] and v['root'] is None,45)
checkpoint=json.loads((ROOT/'archives/PumpedAndDrawn/receipt.json').read_text())['archive']
original=(ROOT/'fork-archive.cs').read_text()
lines=original.splitlines()
lines[1]='const string checkpoint = '+json.dumps(checkpoint)+';'
(ROOT/'fork-continued.cs').write_text('\n'.join(lines)+'\n')
call('fork-continued','continue-fork')
await_ready(lambda v:v['playing'] and v['owned'],55)
for step in ('focus','input-playtest','setup','enable-owned-keyboard'):
    call(step)
if not call('boot-state')['boot'] and not call('runtime-ready').get('player'):
    call('recover-bootstrap','continue-recovered-title')
if call('boot-state')['boot']:
    keys('C')
try:
    await_ready(lambda v:v.get('zone')=='Overworld.19.7.0' and v.get('player')=='2699',14)
except RuntimeError:
    if not call('runtime-ready')['player'] and not call('boot-state')['boot']:
        call('recover-bootstrap','continue-delayed-bootstrap')
    if call('boot-state')['boot']:
        keys('C')
    await_ready(lambda v:v.get('zone')=='Overworld.19.7.0' and v.get('player')=='2699',24)

s=call('bank-state','fresh-continue')
assert next(i for i in s['sites'] if i['ID']=='17249')['volume']==40,s
assert next(i for i in s['sites'] if i['BlueprintName']=='PouredLiquidPool' and (i['x'],i['y'])==(12,18))['volume']==8,s
assert next(i for i in s['contents'] if i['ID']=='9873')['volume']==12,s
assert next(i for i in s['sites'] if i['ID']=='18117')['installed']=='Installed',s
print('fresh Continue',s['tick'],s['hp'],flush=True)
keys('C','N')
menu=call('world-actions','continued-intake-menu')
assert any(r['Command'].startswith('PumpLiquid|17249|12|18|') and not r['IsDisabled'] for r in menu['rows']),menu
take=next(r['Command'] for r in menu['rows'] if r['Command'].startswith('TakeUp|') and not r['IsDisabled'])
call('capture')
time.sleep(.3)
shutil.copyfile(ROOT/'screens/current.png',ROOT/'screens/03-continues-and-takes-up.png')
choose(menu,take)
back_out()
s=call('bank-state','recovered-brace')
assert any(i['ID']=='18117' for i in s['contents']) and not any(i['ID']=='18117' for i in s['sites']),s
assert next(i for i in s['sites'] if i['ID']=='17249')['volume']==40,s
print('brace recovered',s['tick'],s['hp'],flush=True)
keys('F5')
time.sleep(.55)
subprocess.run([sys.executable,'archive.py','RecoveredBrace','continue-fork.json','c6079358f8fc4e4d83fd8416612932e3'],check=True,capture_output=True)
assert call('stop')
await_ready(lambda v:not v['playing'] and v['root'] is None,45)
