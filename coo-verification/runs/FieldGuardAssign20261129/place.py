from play_helpers import *
from caravan_helpers import back_out, choose
from routes import current
from walk import walk
import shutil

def snap(label):
    call('capture')
    time.sleep(.5)
    shutil.copyfile(ROOT/'screens/current.png', ROOT/f'screens/{label}.png')

def delta(cursor, target):
    if cursor != target:
        keys(*(['DownArrow' if cursor < target else 'UpArrow'] * abs(cursor-target)))

back_out()
start=call('current')
if start['zone']=='Overworld.3.6.0': keys('LeftShift+Comma')
if call('current')['zone']=='WorldMap':
    current('depart-morrowfast',zone='WorldMap',x=33,y=9)
    keys('Y')
    current('stump-atlas',zone='WorldMap',x=32,y=8)
    keys('LeftShift+Period')
arrival=current('return-stump',zone='Overworld.2.5.0')
if (arrival['x'],arrival['y'])!=(44,14): walk(44,14,'guard-stance')
before=call('guard-state','adjacent-before-set-down')
guard=next(r for r in before['pack'] if r['BlueprintName']=='CampGuard')
assert before['box']['ID']=='71584' and before['box']['assigned'] is None

if call('current')['mode']=='Normal': keys('I')
pack=call('pack-cursor')
for _ in range(5):
    if pack['panel']==1: break
    keys('Tab'); pack=call('pack-cursor')
assert pack['panel']==1,pack['panel']
keys('Slash','G','U','A','R','D','Enter')
actual=call('pack-cursor')
assert actual['rows'][actual['cursor']]['id']==guard['ID']
keys('Enter')
popup=call('pack-cursor','guard-pack-actions')
target=next(i for i,r in enumerate(popup['actions']) if r['command'] and r['command'].startswith('SetDown|') and r['command'].endswith(f'|43|13|{guard["ID"]}'))
delta(popup['popupCursor'],target)
snap('03-set-down-guard')
keys('Enter');back_out()
after=call('guard-state','guard-installed')
assert after['guard']==[{'ID':guard['ID'],'at':'(43, 13)','held':True,'assigned':None}],after
current('standing-ready-to-assign',mode='Normal')

keys('C','U'); menu=call('world-actions','guard-enroll-choice')
action=next(r for r in menu['rows'] if r['Command'].startswith('AssignFieldGuard|') and not r['IsDisabled'])
assert '2 west' in action['Display'],action
choose(menu,action['Command'])
enrolled=call('guard-state','guard-assigned')
assert enrolled['box']['assigned']==guard['ID'] and enrolled['guard'][0]['assigned']=='71584' and enrolled['weakest']==0,enrolled
assert enrolled['box']['health']==before['box']['health'] and enrolled['box']['contents']==before['box']['contents']
assert {l['Direction'] for l in enrolled['lanes'] if l['Strength']==6}=={'west','southwest','northwest'}
current('assigned-alive',mode='Normal')
keys('C','U'); call('world-actions','assigned-box-menu')
keys('X'); current('assigned-reader',mode='AnnouncementOpen')
snap('04-assigned-coverage')
back_out(); keys('F5'); time.sleep(.5)
subprocess.run([sys.executable,'archive.py','GuardAssigned','fork-receipt.json','50e670c30b6d48feb82756df64bd1cbc'],check=True,capture_output=True)
