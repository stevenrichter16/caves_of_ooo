from caravan_helpers import back_out, call, choose, keys
from craft_controls import open_tab, select, matching
from harvest_route import archive, go_adjacent, state
from walk import DIRECTIONS
from play_helpers import await_ready
from start import start
from verify_examine import capture

def brew():
    start('fork-at-still','mending-start','Overworld.10.10.0')
    before=state('concentrate-before')
    sprigs=matching(before,'MendleafSprig')
    assert len(sprigs)==1 and sprigs[0]['count']==2 and before['nearStill'],before
    assert next(t for t in before['targets'] if t['ID']=='10070')['hp']==13,before
    recipes=open_tab('P','Recipes')
    row=select(recipes,lambda r:r['command']=='PrepareRecipe|concentrate_mendleaf' and r['id']==sprigs[0]['id'],'concentrate-selection')
    assert row['rows'][row['cursor']]['disabled'] is False,row
    capture('02-concentrate-mendleaf.png')
    keys('Enter')
    back_out()
    prepared=state('concentrate-paid')
    concentrate=matching(prepared,'ConcentratedMendleaf')
    assert len(concentrate)==1 and concentrate[0]['reagent']=='vital:2' and not matching(prepared,'MendleafSprig'),prepared
    brew=open_tab('B','Brew')
    select(brew,lambda r:r['id']==concentrate[0]['id'],'mending-selection')
    keys('Space')
    quote=call('brewing-view','mending-preview')
    assert quote['preview']['IsValid'] and 'healing' in (quote['preview']['Properties'] or '').lower(),quote
    keys('Enter')
    back_out()
    made=state('mending-paid')
    dose=matching(made,'BrewedTonic')
    assert len(dose)==1 and dose[0]['healing']=='2d4' and not dose[0]['mixed'],made
    assert matching(made,'HealingTonic')==matching(before,'HealingTonic'),made
    archive('EarnedMending')
    for step in range(5):
        current=state(f'kesset-scout-{step}')
        target=next(t for t in current['targets'] if t['ID']=='10070')
        dx,dy=target['x']-current['x'],target['y']-current['y']
        if max(abs(dx),abs(dy))>1:
            go_adjacent(target,f'approach-kesset-{step}')
            continue
        direction=next(key for sx,sy,key in DIRECTIONS if (sx,sy)==(dx,dy))
        keys('C',direction)
        menu=call('world-actions','earned-dose-old-menu')
        if any(row['Command']=='PickCell' for row in menu['rows']) and not any(row['Command'].startswith('TreatPatient|') for row in menu['rows']):
            choose(menu,'PickCell')
            options=call('world-actions')
            if any(row['Command']=='PickTarget:10070' for row in options['rows']):
                choose(options,'PickTarget:10070')
                menu=call('world-actions','earned-dose-old-menu')
        if menu['target']=='10070':
            break
        back_out()
    else:
        raise RuntimeError('Could not reach original Kesset')
    assert any(row['Command'].startswith('TreatPatient|2706') for row in menu['rows']),menu
    assert not any(row['Command']=='TreatPatient|'+dose[0]['id'] for row in menu['rows']),menu
    capture('03-old-aid-choice.png')
    back_out()
    end=state('earned-dose-blocked')
    assert next(t for t in end['targets'] if t['ID']=='10070')['hp']==13,end
    archive('EarnedMendingAtKesset')
    print('Earned plain dose',dose[0]['id'],'did not appear with two starter tonics beside wounded Kesset at',end['tick'],flush=True)

try:
    brew()
finally:
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda state: not state['playing'] and state['root'] is None,50)
