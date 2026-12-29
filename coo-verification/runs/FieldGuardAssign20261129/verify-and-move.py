from play_helpers import *
from caravan_helpers import choose, back_out
from routes import current
import shutil

def snap(label):
    call('capture'); time.sleep(.5)
    shutil.copyfile(ROOT/'screens/current.png', ROOT/f'screens/{label}.png')

wait_for_keys()
call('stop','stop-assigned')
await_ready(lambda x:not x['playing'] and x['root'] is None,45)
shutil.copyfile('fork-receipt.json','original-fork-receipt.json')
lines=Path('fork-local.cs').read_text().splitlines()
path=json.loads(Path('archives/GuardAssigned/receipt.json').read_text())['archive']
lines[1]='const string checkpoint = '+json.dumps(path)+';'
Path('fork-assigned.cs').write_text('\n'.join(lines)+'\n')
call('fork-assigned','fork-receipt')
await_ready(lambda x:x['playing'] and x['root'] is not None,55)
for action in ('focus','input-playtest','setup','enable-owned-keyboard'): call(action)
if not call('boot-state')['boot'] and not call('runtime-ready').get('player'):
    call('recover-bootstrap','recovered-assigned-title')
    assert call('boot-state')['boot']
keys('C')
await_ready(lambda x:x.get('zone')=='Overworld.2.5.0',55)
restored=call('guard-state','assigned-after-continue')
expected=json.loads(Path('guard-assigned.json').read_text())['data']['result']
assert restored==expected,(restored,expected)
print('Fresh Continue retained exact guard assignment and ratings.',flush=True)
keys('C','U','X')
current('continued-examine',mode='AnnouncementOpen',tick=restored['tick'])
back_out()

if restored['hp'] < 20:
    keys('I')
    pack=call('pack-cursor')
    for _ in range(5):
        if pack['panel']==1: break
        keys('Tab'); pack=call('pack-cursor')
    assert pack['panel']==1
    keys('Slash','H','E','A','L','Enter')
    pack=call('pack-cursor')
    assert pack['rows'][pack['cursor']]['bp']=='HealingTonic'
    keys('Enter')
    pack=call('pack-cursor','healing-selection')
    selected=next(index for index,row in enumerate(pack['actions']) if row['command']=='Apply')
    distance=selected-pack['popupCursor']
    if distance: keys(*(['DownArrow' if distance>0 else 'UpArrow']*abs(distance)))
    keys('Enter'); back_out()
pre_move=call('guard-state','before-real-guard-move')
assert pre_move['hp']>0

keys('C','Y'); menu=call('world-actions','guard-move-menu')
assert any(r['Command'].startswith('MovePick|') for r in menu['rows'])
keys('M','N','RightArrow','DownArrow','Enter')
repositioned=call('guard-state','guard-moved-inactive')
assert repositioned['guard']==[{'ID':restored['guard'][0]['ID'],'at':'(45, 15)','held':True,'assigned':None}],repositioned
assert repositioned['box']['assigned'] is None and repositioned['lanes'] is None
assert repositioned['tick']==pre_move['tick']+10 and repositioned['hp']>0
keys('C','U'); menu=call('world-actions','guard-reassign-choice')
action=next(r for r in menu['rows'] if r['Command'].startswith('AssignFieldGuard|') and not r['IsDisabled'])
assert '2 south' in action['Display']
choose(menu,action['Command'])
reassigned=call('guard-state','guard-reassigned')
assert reassigned['box']['assigned']==restored['guard'][0]['ID'] and reassigned['guard'][0]['assigned']=='71584'
assert reassigned['box']['contents']==restored['box']['contents'] and reassigned['box']['health']==14
assert {lane['Direction'] for lane in reassigned['lanes'] if lane['Strength']==6}=={'southwest','south','southeast'}
keys('C','U','X')
current('reassigned-examine',mode='AnnouncementOpen',tick=reassigned['tick'])
snap('05-reassigned-south')
back_out(); keys('F5'); time.sleep(.5)
subprocess.run([sys.executable,'archive.py','GuardMoved','fork-receipt.json','50e670c30b6d48feb82756df64bd1cbc'],check=True,capture_output=True)
