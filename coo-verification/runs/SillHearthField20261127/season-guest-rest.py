from earned_flow import *

rest_command='MorrowfastRestGuestBedUntilNextBand'
start=call('runtime-ready')
if not start['playing']:
    fork('GrainCarried')
try:
    opened=call('current')
    if opened['zone']!='Overworld.3.6.0':
        travel_map(33,9,'seasonal-dry-hem')
    walk(32,14,'guest-room-approach')
    keys('C','UpArrow')
    menu=call('world-actions','seasonal-dry-hem-door')
    if any(row['Command']=='OpenMorrowfastDoor' for row in menu['rows']):
        select_world(lambda row:row['Command']=='OpenMorrowfastDoor')
    normal()
    keys('UpArrow','UpArrow','UpArrow')
    current('seasonal-dry-hem-inside',x=32,y=11)
    take('SeasonDryHemDoor','last-fork')
    keys('C','Y')
    menu=call('world-actions','seasonal-guest-rest-offer')
    row=next(row for row in menu['rows'] if row['Command']==rest_command and not row['IsDisabled'])
    print('ordinary guest rest',row,flush=True)
    select_world(lambda candidate:candidate['Command']==rest_command)
    now=current('seasonal-rest-first')
    assert now['tick']%300==0 and now['mode']=='Normal',now
    take('SeasonFirstGuestRest','last-fork')
    keys('C','Y','N')
    before=now
    now=current('seasonal-rest-hotkey')
    assert now['tick']==before['tick']+300 and now['mode']=='Normal',now
    while now['tick']<9600:
        remaining=(9600-now['tick'])//300
        count=min(remaining,3)
        keys(*(['C','Y','N']*count))
        before=now
        now=current(f'seasonal-rest-to-{before["tick"]+300*count}')
        assert now['tick']==before['tick']+300*count and now['mode']=='Normal',now
    assert now['tick']==9600,now
    take('SeasonRestedDryHem','last-fork')
finally:
    leave('season-guest-rest-close')
