from earned_flow import *


def units(s, name):
    return sum(e['count'] for e in s['pack'] if e['BlueprintName']==name)


def target(direction, identity, expected, label):
    keys('C',direction)
    visible=call('world-actions',label)
    if not any(expected(row) for row in visible['rows']):
        options=visible['rows']
        if any(row['Command']=='PickCell' for row in options) and not any(row['Command'].startswith('PickTarget') for row in options):
            select_world(lambda row:row['Command']=='PickCell')
            options=call('world-actions',label+'-cell')['rows']
        pick=next(row for row in options if row['Command'].startswith('PickTarget') and identity in row['Command'])
        select_world(lambda row:row['Command']==pick['Command'])
        visible=call('world-actions',label+'-exact')
    assert any(expected(row) for row in visible['rows']), visible
    return visible


fork('SeasonRestedDryHem')
try:
    travel_map(32,9,'seasonal-bundle-allotment')
    weather=call('season-weather','seasonal-allotment-weather')
    assert weather['zone']=='Overworld.2.6.0' and weather['Valid'] and weather['Season']==1 and not weather['Raining'],weather
    walk(52,12,'seasonal-east-approach')
    walk(52,7,'seasonal-north-shoulder')
    walk(59,7,'seasonal-stand-in-reach')
    target('RightArrow','7200',lambda row:row['Command']=='Harvest' and not row['IsDisabled'],'seasonal-one-finite-stand')
    snap('chaff-01-gatherable-stand')
    select_world(lambda row:row['Command']=='Harvest' and not row['IsDisabled'])
    normal()
    heads=state('seasonal-exact-earned-heads')
    assert units(heads,'KnotflaxSeedHeads')==1,heads
    assert not any(e['ID']=='7200' for e in heads['targets'])
    take('SeasonEarnedHeads','last-fork')
    walk(60,7,'seasonal-stand-cleared')
    def winnow(row): return 'winnow' in row['Display'].lower() and 'chaff' in (row['Display']+' '+row['Hint']).lower() and not row['IsDisabled']
    m=target('DownArrow','7198',winnow,'seasonal-dry-frame-quote')
    row=next(row for row in m['rows'] if winnow(row))
    print('ordinary frame quote',row,flush=True)
    assert 'retain dry chaff' in row['Hint'].lower() or '+ 1 dry knotflax chaff' in row['Hint'].lower(),row
    snap('chaff-02-fair-frame')
    select_world(lambda r:r['Command']==row['Command'])
    normal()
    chaff=state('seasonal-exact-produced-chaff')
    assert units(chaff,'KnotflaxSeedHeads')==0 and units(chaff,'KnotflaxSeed')==1 and units(chaff,'DryKnotflaxChaff')==1
    take('SeasonWinnowedCarry','last-fork')
finally:
    leave('season-workbench-close')
