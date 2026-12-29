import json
from pathlib import Path
import subprocess
import sys
import time

from helpers import ROOT, archive, await_ready, call, choose, enter_game, keys, snap, stop, DIRECTIONS
from play_helpers import wait_for_keys

TOWN = 'Overworld.3.6.0'
FIELD = 'Overworld.2.6.0'
RUNNER = 'morrowfast-owner:allotment-courier'
COUNTER = 'morrowfast-west-bank-produce'
START = json.loads((ROOT.with_name('RouteJournal20261129') / 'archives/NamedWestBankRoute/receipt.json').read_text())
SEND = 'WestBankProduceSend:'

def resume(checkpoint, zone, label):
    enter_game(Path(checkpoint['archive']), checkpoint['files'], zone, label)

def step_to(x, y):
    template = (ROOT / 'walk-path-template.cs').read_text()
    path = ROOT / 'walk-path.cs'
    path.write_text(template.replace('GOAL_X', str(x)).replace('GOAL_Y', str(y)))
    for _ in range(12):
        try:
            result=call('walk-path')
        except RuntimeError as error:
            if 'No safe ordinary walk' in str(error): raise
            time.sleep(.5)
            continue
        route = result['path']
        if not route:
            return
        try:
            keys(*[DIRECTIONS[(step['dx'],step['dy'])] for step in route[:10]])
        except RuntimeError as error:
            print('Native walking command returned an intermittent editor response',str(error)[:100],flush=True)
            try: wait_for_keys()
            except RuntimeError: time.sleep(.5)
    raise RuntimeError(('Walking did not reach the requested square',x,y))

def cross(key, expected):
    for _ in range(4):
        if call('runtime-ready')['zone'] == expected: return
        try: keys(key)
        except RuntimeError:
            try: wait_for_keys()
            except RuntimeError: time.sleep(.5)
        time.sleep(.5)
    await_ready(lambda s: s['zone'] == expected, 25)


def state(label):
    return call('field-state', label)

def course():
    resume(START, TOWN, 'town-start')
    start = state('00-town-start')
    assert start['tick'] == 1010 and start['purse'] == 50, start
    step_to(0,22)
    cross('LeftArrow',FIELD)
    near = state('01-first-field')
    print('Native field entrant and runner', near, flush=True)
    x,y = near['cx'],near['cy']
    for dx,dy in ((-1,0),(0,1),(0,-1),(1,0),(-1,1),(1,1),(-1,-1),(1,-1)):
        try:
            step_to(x+dx,y+dy)
            here = state('02-field-approach')
        except (RuntimeError, AssertionError):
            continue
        if (here['x'],here['y']) == (x+dx,y+dy):
            keys('C',DIRECTIONS[(-dx,-dy)])
            menu = call('world-actions','02-book-menu')
            if menu['target'] != RUNNER and menu['picker']:
                row = next((r for r in menu['rows'] if r['Command'] == 'PickTarget:'+RUNNER),None)
                if row:
                    choose(row['display'])
                    menu = call('world-actions','02-book-menu')
            if menu['target'] == RUNNER and any(r['Command'].startswith(SEND) for r in menu['rows']):
                break
            keys('Escape')
    else:
        raise RuntimeError('No reachable native dispatch menu')
    snap('01-field-dispatch')
    choose(next(row['display'] for row in menu['rows'] if row['Command'].startswith(SEND)))
    booked = state('03-booked')
    assert booked['purse'] == 50 and booked['pending'] and booked['pendingCarrier'] == RUNNER, booked
    print('Booked actual field crop', booked, flush=True)
    step_to(79,22)
    for i in range(14):
        standing = state('04-source-ready')
        if standing['ReadyToCross']: break
        keys('Period','Period','Period')
    else:
        raise RuntimeError(('The loaded carrier did not reach the source lane',standing))
    assert (standing['x'],standing['y'],standing['cx'],standing['cy']) == (79,22,79,21),standing
    assert standing['pending'] == booked['pending'] and standing['purse'] == 50,standing
    keys('F5')
    checkpoint = archive('SourceReady','town-start-fork.json',standing['tick'])
    stop('source-ready')
    return checkpoint

def open_crossing(checkpoint):
    resume(checkpoint,FIELD,'ready-clear')
    standing = state('05-source-ready-continue')
    assert standing['ReadyToCross'] and standing['registration'],standing
    cross('RightArrow',TOWN)
    arrival = state('06-crossed')
    assert (arrival['x'],arrival['y'])==(0,22) and arrival['courierZone']==TOWN and arrival['registration'],arrival
    assert arrival['pending']==standing['pending'] and arrival['purse']==50 and arrival['Budget']==8,arrival
    snap('02-loaded-crossing')
    landed = archive('TownArrival','ready-clear-fork.json',standing['tick'])
    stop('clear-arrival')
    resume(landed,TOWN,'town-load')
    restored = state('07-crossing-continue')
    assert (restored['cx'],restored['cy']) == (0,21) and restored['registration'],restored
    assert restored['pending']==standing['pending'] and restored['purse']==50,restored
    step_to(21,13)
    for i in range(20):
        final = state('08-paid')
        if final['purse']==58: break
        keys('Period','Period','Period')
    else:
        raise RuntimeError(('Loaded carrier never delivered',final))
    assert final['received']['id'] == standing['pending']['id'] and final['Budget']==0 and not final['pending'],final
    keys('C','N')
    menu = call('world-actions','08-paid-menu')
    assert menu['target']==COUNTER,menu
    snap('03-packed-receipt')
    keys('Escape','F5')
    done=archive('Paid','town-load-fork.json',final['tick'])
    stop('paid')
    resume(done,TOWN,'paid-load')
    reopened = state('09-paid-continue')
    assert reopened['purse']==58 and reopened['received']==final['received'] and not reopened['pending'],reopened
    stop('paid-load')

def blocked_crossing(checkpoint):
    resume(checkpoint,FIELD,'ready-block')
    initial = state('10-block-ready')
    call('control-block','control-block')
    cross('RightArrow',TOWN)
    blocked = state('11-blocked')
    assert (blocked['x'],blocked['y'])==(0,22) and blocked['courierZone']==FIELD and not blocked['registration'],blocked
    assert (blocked['cx'],blocked['cy']) == (79,21) and blocked['pending']==initial['pending'],blocked
    assert blocked['purse']==50 and blocked['Budget']==8 and blocked['ReadyToCross'],blocked
    snap('04-blocked-landing-control')
    parked=archive('BlockedArrival','ready-block-fork.json',initial['tick'])
    stop('blocked')
    resume(parked,TOWN,'blocked-load')
    restored=state('12-blocked-continue')
    assert restored['courierZone']==FIELD and restored['pending']==blocked['pending'] and not restored['registration'],restored
    stop('blocked-load')

if __name__ == '__main__':
    process = sys.argv[1] if len(sys.argv)>1 else 'all'
    call('final-environment', f'{process}-environment-before')
    try:
        if process in ('all','course'):
            checkpoint=course()
            print('Source ready checkpoint', checkpoint['archive'], flush=True)
        else:
            checkpoint=json.loads((ROOT/'archives/SourceReady/receipt.json').read_text())
        if process in ('all','clear'): open_crossing(checkpoint)
        if process in ('all','blocked'): blocked_crossing(checkpoint)
        print(process,'verified in ordinary GameBootstrap play',flush=True)
    finally:
        stop('final-cleanup')
        call('final-environment', f'{process}-environment-after')
