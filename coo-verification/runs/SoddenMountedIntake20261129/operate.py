from play_helpers import *
from caravan_helpers import choose, back_out
import shutil

def capture(label):
    call('capture')
    time.sleep(.35)
    shutil.copyfile(ROOT/'screens/current.png',ROOT/f'screens/{label}.png')

def menu(direction,label):
    keys('C',direction)
    return call('world-actions',label)

def row(view,prefix):
    return next(a['Command'] for a in view['rows'] if a['Command'].startswith(prefix) and not a['IsDisabled'])

v=menu('N','bank-set-down-menu')
cmd=row(v,'SetDown|')
print('placement options',[(a['Display'],a['IsDisabled']) for a in v['rows']],flush=True)
choose(v,cmd);back_out()
s=call('bank-state','installed-brace')
assert any(i['BlueprintName']=='CampPumpIntake' and (i['x'],i['y'])==(13,18) and i['installed']=='Installed' for i in s['sites']),s
view=menu('N','stroke-menu')
cmd=row(view,'PumpLiquid|17249|12|18|')
print('outlet options',[a['Display'] for a in view['rows'] if a['Command'].startswith('PumpLiquid|')],flush=True)
capture('01-braced-intake-outlets')
choose(view,cmd);back_out()
s=call('bank-state','first-stroke')
stock=next(i for i in s['sites'] if i['ID']=='17249')
outlet=next(i for i in s['sites'] if i['BlueprintName']=='PouredLiquidPool' and (i['x'],i['y'])==(12,18))
assert stock['volume']==40 and outlet['volume']==20,s
print('one stroke',stock['volume'],outlet['volume'],s['tick'],s['hp'],flush=True)
view=menu('DownArrow','outlet-fill-menu')
print('outlet actions',[(a['Display'],a['Command']) for a in view['rows']],flush=True)
cmd=row(view,'FillLiquid|')
capture('02-flask-at-outlet')
choose(view,cmd);back_out()
s=call('bank-state','filled-from-outlet')
assert any(i['ID']=='9873' and i['volume']==12 for i in s['contents']),s
assert next(i for i in s['sites'] if i['ID']==outlet['ID'])['volume']==8,s
print('flask filled',s['tick'],s['hp'],flush=True)
keys('F5')
time.sleep(.5)
subprocess.run([sys.executable,'archive.py','PumpedAndDrawn','fork-receipt.json','c6079358f8fc4e4d83fd8416612932e3'],check=True,capture_output=True)
