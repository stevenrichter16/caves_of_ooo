import subprocess,sys
from caravan_helpers import call,choose,keys
from start import start
from walk import walk,DIRECTIONS
from verify_examine import capture
from play_helpers import ROOT,await_ready

def find_target(state, predicate):
    return next(e for e in state['targets'] if predicate(e))

def archive(name):
    keys('F5')
    subprocess.run([sys.executable,str(ROOT/'archive.py'),name,'mending-start.json'],
                   check=True,capture_output=True)

def state(name=None):
    return call('remedy-state',name)

def go_adjacent(owner,label):
    grid = call('grid')
    choices = [(owner['x']-dx,owner['y']-dy,key) for dx,dy,key in DIRECTIONS
               if 0 <= owner['x']-dx < len(grid['rows'][0]) and 0 <= owner['y']-dy < len(grid['rows'])
               and grid['rows'][owner['y']-dy][owner['x']-dx] in '.@']
    choices.sort(key=lambda step:max(abs(step[0]-grid['x']),abs(step[1]-grid['y'])))
    target=choices[0]
    walk(*target[:2],label)
    return target[2]

def enter_atlas(x,y):
    now=call('current')
    dx,dy=x-now['x'],y-now['y']
    keys(*(['UpArrow' if dy<0 else 'DownArrow']*abs(dy)+['LeftArrow' if dx<0 else 'RightArrow']*abs(dx)))
    check=state('atlas-'+str(x)+'-'+str(y))
    assert (check['x'],check['y'],check['zone'])==(x,y,'WorldMap'),check
    keys('LeftShift+Period')

def harvest():
    existing=sys.argv[1:]==['patch']
    if existing:
        start('fork-patch','mending-start','Overworld.2.6.0')
    else:
        start('fork-wounded','mending-start','Overworld.10.10.0')
        initial=state('sill-initial')
        patient=find_target(initial,lambda e:e['ID']=='10070')
        assert patient['hp']==13 and initial['zone']=='Overworld.10.10.0',initial
        keys('LeftShift+Comma')
        enter_atlas(32,9)
    current=state('grove-arrival')
    assert current['zone']=='Overworld.2.6.0',current
    examined=set()
    for index in range(5):
        if sum(i['count'] for i in current['items'] if i['bp']=='MendleafSprig')>=2:
            break
        plants=[e for e in current['targets'] if e['bp']=='MendleafPlant' and e['spent'] is False and e['ID'] not in examined]
        if not plants:
            break
        original=min(plants,key=lambda e:max(abs(e['x']-current['x']),abs(e['y']-current['y'])))
        direction=go_adjacent(original,f'approach-plant-{index}')
        examined.add(original['ID'])
        current=state(f'plant-{index}-reached')
        if index==0 and not existing:
            archive('PatchApproach')
        keys('C',direction)
        menu=call('world-actions',f'mendleaf-{index}-menu')
        if not any(row['Command']=='Harvest' for row in menu['rows']) and any(row['Command']=='PickCell' for row in menu['rows']):
            choose(menu,'PickCell')
            menu=call('world-actions')
            choose(menu,'PickTarget:'+original['ID'])
            menu=call('world-actions')
        if menu['target']!=original['ID'] or not any(row['Command']=='Harvest' for row in menu['rows']):
            print('No harvest for exact plant',original['ID'],current['targets'],flush=True)
            keys('Escape')
            continue
        capture('01-harvest-mendleaf.png')
        choose(menu,'Harvest')
        current=state(f'after-mendleaf-{index}')
    assert sum(i['count'] for i in current['items'] if i['bp']=='MendleafSprig')>=2,current
    archive('TwoMendleaf')
    keys('LeftShift+Comma')
    enter_atlas(40,13)
    at=state('sill-return')
    patient=find_target(at,lambda e:e['ID']=='10070')
    assert patient['hp']==13 and at['zone']=='Overworld.10.10.0',at
    still=find_target(at,lambda e:e['ID']=='9990')
    go_adjacent(still,'return-to-original-still')
    earned=state('mendleaf-at-still')
    assert earned['nearStill'],earned
    archive('MendleafAtSill')
    print('Same-world mendleaf beside Sill still, wounded Kesset unchanged.',earned['tick'],earned['items'],flush=True)

if __name__=='__main__':
    try:
        harvest()
    finally:
        if call('runtime-ready')['owned']:
            call('stop')
            await_ready(lambda v:not v['playing'] and v['root'] is None,50)
