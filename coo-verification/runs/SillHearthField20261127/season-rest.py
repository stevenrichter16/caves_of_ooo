from earned_flow import *

fork('GrainCarried')
try:
    travel_map(33,9,'seasonal-dry-hem')
    s=call('season-nearby','seasonal-dry-hem-layout')
    assert s['zone']=='Overworld.3.6.0',s
    door=next(e for e in s['objects'] if (e['x'],e['y'])==(32,13))
    print('door',door,flush=True)
    walk(32,14,'guest-room-approach')
    if door['blocks']:
        keys('C','UpArrow')
        door_menu=call('world-actions','seasonal-dry-hem-door')
        if any(not row['IsDisabled'] and row['Display'].lower().strip()=='open' for row in door_menu['rows']):
            select_world(lambda row:not row['IsDisabled'] and row['Display'].lower().strip()=='open')
        else:
            print('Door rows',door_menu,flush=True)
        normal()
    current('guest-room-door-approach',x=32,y=14)
    keys('UpArrow','UpArrow')
    current('seasonal-dry-hem-inside',x=32,y=12)
    s=call('season-nearby','seasonal-before-bed')
    bed=next(e for e in s['objects'] if (e['x'],e['y'])==(31,10))
    print('bed',bed,flush=True)
    assert bed['IsInterior'] and not bed['owner'] and not bed['occupied'],bed
    walk(bed['x'],bed['y'],'seasonal-guest-bed')
    state('seasonal-room-spawned')
    take('SeasonDryHemBed','last-fork')
    keys('C','Period')
    m=call('world-actions','seasonal-rest-offer')
    if not any(row['Command']=='SleepUntilNextBand' for row in m['rows']):
        pick=next(row for row in m['rows'] if row['Command'].startswith('PickTarget') and bed['ID'] in row['Command'])
        select_world(lambda row:row['Command']==pick['Command'])
        m=call('world-actions','seasonal-rest-exact-bed')
    row=next(row for row in m['rows'] if row['Command']=='SleepUntilNextBand' and not row['IsDisabled'])
    print('ordinary rest row',row,flush=True)
    select_world(lambda candidate:candidate['Command']==row['Command'])
    now=current('seasonal-rest-first')
    assert now['tick']%300==0 and now['mode']=='Normal', now
    take('SeasonFirstRest','last-fork')
    # Check the quote and resulting tick for each ordinary rest. Camps keep their usual safety checks.
    for i in range(22):
        if now['tick']>=9600: break
        keys('C','Period')
        m=call('world-actions')
        if not any(row['Command']=='SleepUntilNextBand' for row in m['rows']):
            pick=next(row for row in m['rows'] if row['Command'].startswith('PickTarget') and bed['ID'] in row['Command'])
            select_world(lambda candidate:candidate['Command']==pick['Command'])
            m=call('world-actions')
        row=next(row for row in m['rows'] if row['Command']=='SleepUntilNextBand' and not row['IsDisabled'])
        select_world(lambda candidate:candidate['Command']==row['Command'])
        before=now
        now=current(f'seasonal-rest-band-{i:02d}')
        assert now['tick']==before['tick']+300 and now['mode']=='Normal',now
    assert now['tick']==9600,now
    take('SeasonRestedDryHem','last-fork')
finally:
    leave('season-rest-close')
