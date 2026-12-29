from play_helpers import *
from importlib.machinery import SourceFileLoader
m=SourceFileLoader('record_game',str(ROOT/'record-game.py')).load_module()
rec=Path('/Users/steven/coo-verification/runs/PackRecipes20261127/record-owned-window')
out=ROOT/'bandage-window.mp4'
keys('P')
view=call('recipes-view','bandage-opened-recipes')
choices=[i for i,v in enumerate(view['rows']) if not v['header']]
edge=next(i for i in choices if view['rows'][i]['name']=='serrated_kit')
distance=choices.index(edge)-choices.index(view['cursor'])
if distance>0: keys(*['DownArrow']*distance)
v=call('recipes-view','bandage-unavailable')
assert v['cursor']==edge and v['tick']==7450 and v['rows'][edge]['disabled']
m.snap('04-missing-material')
process=subprocess.Popen([str(rec),'record','88302','1379',str(out),'16','24'],text=True,stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
try:
    for line in process.stdout:
        print(line.strip(),flush=True)
        if 'RECORDING_STARTED' in line: break
    else: raise RuntimeError('Recording did not start')
    time.sleep(.9)
    keys('Enter')
    refused=call('recipes-view','serrated-refused')
    assert refused['tick']==7450 and refused['cursor']==edge
    target=next(i for i in choices if view['rows'][i]['name']=='bandage')
    distance=choices.index(target)-choices.index(edge)
    keys(*[('DownArrow' if distance>0 else 'UpArrow')]*abs(distance))
    b=call('recipes-view','bandage-ready')
    assert b['cursor']==target and b['rows'][target]['label']=='Knotflax bandage'
    m.snap('05-medical-supplies')
    time.sleep(.9)
    keys('Enter')
    a=call('recipes-view','bandage-after')
    assert a['tick']==7460 and any(x['bp']=='KnotflaxBandage' for x in a['items'])
    assert not any(x['id']=='15127' for x in a['items'])
    keys('I','Tab')
    m.snap('06-bandage-in-inventory')
    print('Confirmed one earned cord became one bandage at 7460.',flush=True)
finally:
    print(process.communicate(timeout=25)[0],flush=True)
    assert process.returncode==0
