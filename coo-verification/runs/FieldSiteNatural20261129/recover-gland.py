from walk import *
from caravan_helpers import choose,back_out,keep
import shutil

def snap(label):
    call('capture');time.sleep(.55)
    shutil.copyfile(ROOT/'screens/current.png',ROOT/f'screens/{label}.png')

s=call('site-state'); assert s['tick']==9740 and s['intercepted'] and s['hp']==29,s
walk(48,13,'return-to-the-stump-site')
s=call('site-state','back-near-interception'); print('near',s['x'],s['y'],s['hp'],s['tick'],s['corpses'],flush=True)
assert s['boxHP']==14 and s['intercepted'] and s['corpses'][0]['source']=='urqu:-1:s2',s
keys('LeftArrow'); s=call('site-state','gland-recovery-stance'); assert (s['x'],s['y'])==(47,13) and s['hp']>0,s
keys('C','LeftArrow');menu=call('world-actions','corpse-chooser'); print('corpse menu',menu,flush=True)
corpse=s['corpses'][0]['ID']
picker=f'PickTarget:{corpse}'
if any(row['Command']==picker and not row['IsDisabled'] for row in menu['rows']):
    choose(menu,picker);menu=call('world-actions','corpse-harvest-menu')
else:
    call('world-actions','corpse-harvest-menu')
assert any(row['Command']=='Harvest' and not row['IsDisabled'] for row in menu['rows']),menu
snap('02-recover-from-exact-snake')
choose(menu,'Harvest');back_out()
s=call('site-state','recovered-gland'); print('recovered',s,flush=True)
assert s['hp']>0 and s['boxHP']==14 and s['intercepted'] and s['attempted'] and s['AttackerID']=='urqu:-1:s2',s
assert s['corpses']==[],s
assert sum(item['count'] for item in s['pack'] if item['BlueprintName']=='VenomGland')==1,s
assert s['xp']==28 and s['stock']==[{'ID':'71586','BlueprintName':'LakePerch','count':2}],s
snap('03-gland-recovered')
keys('F5');time.sleep(.55)
subprocess.run([sys.executable,'archive.py','Recovered','fork-receipt.json','50e670c30b6d48feb82756df64bd1cbc'],check=True,capture_output=True)
