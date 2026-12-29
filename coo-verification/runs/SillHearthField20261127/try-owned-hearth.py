
from earned_flow import *

def all_units(s,blueprint):
    return sum(e['count'] for e in s['pack'] if e['BlueprintName']==blueprint)

def hearth_state(s):
    return next(e for e in s['targets'] if e['ID']=='9886')

def open_pack_search(query):
    keys('I')
    if call('action-popup')['panel']==0: keys('Tab')
    if call('action-popup')['query']!=query: keys('Slash',*list(query.upper()),'Enter')
    keys('Enter')
    return call('action-popup')

fork('GrainCarried')
try:
    travel_map(42,12,'portable-camp-wild')
    s=state('camp-wild-arrival')
    assert s['zone']=='Overworld.12.9.0'
    popup=open_pack_search('hearth')
    assert popup['subject']=='9886',popup
    row=next(row for row in popup['actions'] if 'Command=SetDown|' in row and row.split('Command=SetDown|',1)[1].split(' | ',1)[0].endswith('|9886'))
    quoted=row.split('Command=',1)[1].split(' | ',1)[0]
    select_item('Command='+quoted)
    normal()
    placed=state('set-down-paid-hearth')
    h=hearth_state(placed)
    assert h['fuel']==0 and not h['light'] and h['install']=='Installed' and h['marker']=='player:9886',placed
    assert all_units(placed,'CampHearth')==0
    empty=aim('9886','empty-owned-hearth-menu')
    refusal=next(r for r in empty['rows'] if r['DisabledCode']=='no_fuel' and r['Display']=='relight coals from flame')
    assert 'salvaged timber' in refusal['DisabledReason'] and 'dry knotflax chaff' in refusal['DisabledReason'],empty
    select_world(lambda r:r['DisabledCode']=='no_fuel' and r['Display']=='relight coals from flame')
    cold=state('empty-hearth-free-refusal')
    assert cold['tick']==placed['tick'] and hearth_state(cold)==h and cold['pack']==placed['pack']
    snap('04-owned-hearth-fuel-hint')
    normal()
    m=aim('9886','feed-owned-hearth')
    assert any(r['Command']=='FeedCookingFire' and not r['IsDisabled'] for r in m['rows']),m
    select_world(lambda r:r['Command']=='FeedCookingFire')
    fed=state('one-timber-in-owned-hearth')
    assert fed['tick']==placed['tick']+10 and hearth_state(fed)['fuel']==10 and not hearth_state(fed)['light']
    assert all_units(fed,'SalvagedTimber')==0
    m=aim('9886','kindle-exact-owned-hearth')
    assert any(r['Command'].startswith('KindleFuel|') and '7133' in r['Command'] for r in m['rows']),m
    select_world(lambda r:r['Command'].startswith('KindleFuel|') and '7133' in r['Command'])
    lit=state('lit-the-owned-hearth')
    assert all_units(lit,'FireMoss')==0 and hearth_state(lit)['light'] and hearth_state(lit)['fuel']>0
    take('LitOwnedHearth','last-fork')
    m=aim('9886','cook-on-exact-owned-hearth')
    cook=next(r for r in m['rows'] if r['Command']=='Cook' and 'emberwheat' in r['Display'].lower() and not r['IsDisabled'])
    select_world(lambda r:r['Display']==cook['Display'] and r['Command']=='Cook')
    cooked=state('portable-toasted-grain')
    assert cooked['tick']==lit['tick']+10 and all_units(cooked,'ToastedEmberwheat')==all_units(lit,'Emberwheat'),cooked
    assert all_units(cooked,'Emberwheat')==0 and hearth_state(cooked)['light']
    snap('05-meal-from-the-owned-hearth')
    take('CookedOnOwnedHearth','last-fork')
    m=aim('9886','recover-the-deployed-hearth')
    select_world(lambda r:r['Command'].startswith('TakeUp|') and '9886' in r['Command'])
    packed=state('packed-with-remaining-fuel')
    assert all_units(packed,'CampHearth')==1 and not any(e['ID']=='9886' for e in packed['targets'])
    kit=next(e for e in packed['pack'] if e['ID']=='9886')
    assert kit['fuel']==hearth_state(cooked)['fuel'] and not kit['light']
    take('PackedAfterCooking','last-fork')
finally:
    leave('earned-hearth-field-finish')

fork('PackedAfterCooking')
try:
    fresh=state('fresh-owned-packed-hearth')
    assert all(packed[k]==fresh[k] for k in ('zone','x','y','tick','hp','drams','pack')),fresh
finally:
    leave('earned-hearth-fresh-continue')
