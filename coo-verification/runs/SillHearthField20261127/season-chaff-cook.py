from earned_flow import *


def units(s, blueprint):
    return sum(e['count'] for e in s['pack'] if e['BlueprintName']==blueprint)


def kit(s):
    return next(e for e in s['targets'] if e['ID']=='9886')


def exactly(s, blueprint):
    return next(e for e in s['pack'] if e['BlueprintName']==blueprint)


fork('SeasonWinnowedCarry')
try:
    start=state('seasonal-chaff-ready')
    chaff_id=exactly(start,'DryKnotflaxChaff')['ID']
    seed_id=exactly(start,'KnotflaxSeed')['ID']
    assert exactly(start,'SalvagedTimber')['ID']=='15311' and exactly(start,'FireMoss')['ID']=='7133'
    assert exactly(start,'CampHearth')['ID']=='9886' and exactly(start,'Emberwheat')['ID']=='15393'
    travel_map(34,8,'seasonal-stump-field')
    s=state('seasonal-stump-clearing')
    assert s['zone']=='Overworld.4.5.0',s
    keys('I')
    if call('action-popup')['panel']==0: keys('Tab')
    if call('action-popup')['query']!='hearth': keys('Slash',*list('HEARTH'),'Enter')
    keys('Enter')
    popup=call('action-popup','seasonal-pack-install')
    assert popup['subject']=='9886',popup
    row=next(row for row in popup['actions'] if 'Command=SetDown|' in row and row.split('Command=SetDown|',1)[1].split(' | ',1)[0].endswith('|9886'))
    select_item('Command='+row.split('Command=',1)[1].split(' | ',1)[0])
    normal()
    placed=state('seasonal-bought-hearth-deployed')
    assert kit(placed)['fuel']==0 and kit(placed)['install']=='Installed',placed
    competing = [fire for fire in placed['targets'] if fire['ID'] != '9886' and fire['cookingFire'] and fire['light']
                 and max(abs(fire['x']-placed['x']),abs(fire['y']-placed['y']))<=1]
    assert not competing, competing
    take('SeasonChaffPlacedHearth','last-fork')
    m=aim('9886','seasonal-exact-chaff-fuel-quote')
    row=next(r for r in m['rows'] if 'dry knotflax chaff' in r['Display'].lower() and '+5 fuel' in r['Display'] and not r['IsDisabled'])
    assert any(r['Command']=='FeedCookingFire' and not r['IsDisabled'] for r in m['rows']),m
    snap('chaff-03-fuel-alternatives')
    select_world(lambda r:r['Command']==row['Command'])
    fed=state('seasonal-chaff-fuels-exact-hearth')
    assert fed['tick']==placed['tick']+10 and kit(fed)['fuel']==5 and not kit(fed)['light']
    assert units(fed,'DryKnotflaxChaff')==0 and exactly(fed,'SalvagedTimber')['ID']=='15311' and exactly(fed,'KnotflaxSeed')['ID']==seed_id
    assert not any(e['ID']==chaff_id for e in fed['pack'])
    take('SeasonChaffFueledHearth','last-fork')
    m=aim('9886','seasonal-kindling-for-chaff')
    select_world(lambda r:r['Command'].startswith('KindleFuel|') and '7133' in r['Command'])
    lit=state('seasonal-chaff-burning')
    assert kit(lit)['fuel']==4.75 and kit(lit)['light'] and units(lit,'FireMoss')==0
    m=aim('9886','seasonal-heat-cooks-grain')
    cook=next(r for r in m['rows'] if r['Command']=='Cook' and 'emberwheat' in r['Display'].lower() and not r['IsDisabled'])
    select_world(lambda r:r['Command']=='Cook' and r['Display']==cook['Display'])
    cooked=state('seasonal-one-toasted-grain')
    assert cooked['tick']==lit['tick']+10 and kit(cooked)['fuel']==4.5 and kit(cooked)['light']
    assert units(cooked,'Emberwheat')==0 and units(cooked,'ToastedEmberwheat')==1 and units(cooked,'CampHearth')==0
    assert exactly(cooked,'SalvagedTimber')['ID']=='15311' and exactly(cooked,'KnotflaxSeed')['ID']==seed_id
    snap('chaff-04-toast-with-timber-saved')
    take('SeasonChaffCooked','last-fork')
finally:
    leave('season-chaff-cook-close')

fork('SeasonChaffCooked')
try:
    fresh=state('seasonal-chaff-fresh-continue')
    assert all(fresh[k]==cooked[k] for k in ('zone','x','y','tick','hp','drams','pack'))
    assert kit(fresh)==kit(cooked)
finally:
    leave('season-chaff-fresh-close')
