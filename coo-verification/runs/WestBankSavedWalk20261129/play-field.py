import json
from pathlib import Path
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
WALK_NAME = 'west bank'
BOOKING = 'send one hearthbulb with Nell via ' + WALK_NAME
DEFAULT_BOOKING = 'send one hearthbulb with Nell'

def resume(checkpoint, zone, label):
    enter_game(Path(checkpoint['archive']), checkpoint['files'], zone, label)

def step_to(x, y, observe=None):
    template = (ROOT / 'walk-path-template.cs').read_text()
    path = ROOT / 'walk-path.cs'
    path.write_text(template.replace('GOAL_X', str(x)).replace('GOAL_Y', str(y)))
    for _ in range(18 if observe else 12):
        try:
            result=call('walk-path')
        except RuntimeError as error:
            if 'No safe ordinary walk' in str(error): raise
            time.sleep(.5)
            continue
        route = result['path']
        if not route:
            return
        directions = [DIRECTIONS[(step['dx'],step['dy'])] for step in route[:(5 if observe else 10)]]
        try:
            if observe:
                for direction in directions:
                    keys(direction)
                    observe()
            else:
                keys(*directions)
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


def state(label=None):
    return call('field-state', label)

class WalkTrace:
    def __init__(self, leg, after_record=None):
        self.file = ROOT / (leg + '-walk-trace.jsonl')
        self.file.write_text('')
        self.rows = []
        self.after_record = after_record

    def record(self):
        observation = state()
        names = ('tick','x','y','zone','cx','cy','courierZone','miraX','miraY','ReadyToCross',
                 'Next','DetourTarget','DetourRemaining','requiredVisits','pending','received','Note','purse')
        row = {name: observation[name] for name in names}
        if not self.rows or row != self.rows[-1]:
            self.rows.append(row)
            with self.file.open('a') as output:
                output.write(json.dumps(row) + '\n')
            if self.after_record:
                self.after_record(observation)
        return observation

def active_booking(menu, label):
    return next((row for row in menu['rows'] if row['display'] == label and not row['IsDisabled']
                 and row['Command'].startswith(SEND)), None)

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
            if menu['target'] == RUNNER and active_booking(menu, BOOKING):
                break
            keys('Escape')
    else:
        raise RuntimeError(('No reachable native saved-walk booking', BOOKING, menu))
    assert active_booking(menu, DEFAULT_BOOKING), menu
    ix=next(i for i,row in enumerate(menu['rows']) if row['display']==BOOKING)
    difference=ix-menu['cursor']
    if difference: keys(*(['DownArrow' if difference>0 else 'UpArrow']*abs(difference)))
    snap('01-field-dispatch')
    choose(BOOKING)
    booked = state('03-booked')
    assert booked['purse'] == 50 and booked['pending'] and booked['pendingCarrier'] == RUNNER, booked
    assert booked['BookedWalk']['Name'] == WALK_NAME and isinstance(booked['Next'], int), booked
    required = next(visit for visit in booked['requiredVisits'] if (visit['zone'],visit['x'],visit['y']) == (FIELD,71,12))
    print('Booked actual field crop', booked, flush=True)
    def capture_required(now):
        if any(p['standingHere'] and (p['x'],p['y'])==(71,12) for p in now['requiredVisits']):
            snap('02-required-stop')
    trace = WalkTrace('source',capture_required)
    trace.record()
    step_to(79,22,trace.record)
    for _ in range(48):
        standing = trace.record()
        if standing['ReadyToCross']: break
        keys('Period')
    else:
        raise RuntimeError(('The loaded carrier did not reach the source lane',standing))
    standing = state('04-source-ready')
    assert (standing['x'],standing['y'],standing['cx'],standing['cy']) == (79,22,79,21),standing
    assert standing['pending'] == booked['pending'] and standing['purse'] == 50,standing
    visits = [row for row in trace.rows for point in row['requiredVisits']
              if point['index'] == required['index'] and point['standingHere']]
    assert visits and standing['Next'] > required['index'], (required,trace.file)
    (ROOT/'required-visit.json').write_text(json.dumps(visits[0],indent=2)+'\n')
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
    landed = archive('TownArrival','ready-clear-fork.json',standing['tick'])
    stop('clear-arrival')
    resume(landed,TOWN,'town-load')
    restored = state('07-crossing-continue')
    assert (restored['cx'],restored['cy']) == (0,21) and restored['registration'],restored
    assert restored['pending']==standing['pending'] and restored['purse']==50,restored
    assert restored['BookedWalk']==standing['BookedWalk'] and restored['Next']>=standing['Next'],restored
    town_receipt = 'town-load-fork.json'
    def preserve_detour(now):
        nonlocal town_receipt
        if town_receipt != 'town-load-fork.json' or not now['pending'] or now['DetourTarget'] is None:
            return
        if (now['miraX'],now['miraY']) != (16,14) or now['cx'] != 16 or now['cy'] not in (13,15):
            return
        if not now['DetourRemaining'] or now['DetourTarget'] < 0:
            return
        snap('03-detour-around-mira')
        state('detour-save')
        keys('F5')
        saved=archive('Detour',town_receipt,now['tick'])
        stop('detour-branch')
        resume(saved,TOWN,'detour-load')
        reopened=state('detour-continue')
        assert now==reopened,(now,reopened)
        town_receipt='detour-load-fork.json'
    trace = WalkTrace('town',preserve_detour)
    trace.record()
    step_to(21,13,trace.record)
    for _ in range(60):
        final = trace.record()
        if final['purse']==58: break
        keys('Period')
    else:
        raise RuntimeError(('Loaded carrier never delivered',final))
    final = state('08-paid')
    assert final['received']['id'] == standing['pending']['id'] and final['Budget']==0 and not final['pending'],final
    detour = next((i for i,row in enumerate(trace.rows) if (row['miraX'],row['miraY']) == (16,14)
                   and row['cx'] == 16 and row['cy'] in (13,15) and row['pending']),None)
    assert detour is not None, ('No observed loaded detour around Mira', trace.file)
    rejoin = next((row for row in trace.rows[detour+1:] if row['cy'] == 14 and 17 <= row['cx'] <= 21
                   and row['pending']),None)
    assert rejoin is not None, ('No observed loaded rejoin',trace.file)
    (ROOT/'mira-detour.json').write_text(json.dumps({'detour':trace.rows[detour],'rejoin':rejoin},indent=2)+'\n')
    keys('C','N')
    menu = call('world-actions','08-paid-menu')
    assert menu['target']==COUNTER,menu
    snap('04-paid-receipt')
    keys('Escape','F5')
    done=archive('Paid',town_receipt,final['tick'])
    stop('paid')
    resume(done,TOWN,'paid-load')
    reopened = state('09-paid-continue')
    assert reopened==final,reopened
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
    snap('05-blocked-landing-control')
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
        if process == 'blocked': blocked_crossing(checkpoint)
        print(process,'verified in ordinary GameBootstrap play',flush=True)
    finally:
        stop('final-cleanup')
        call('final-environment', f'{process}-environment-after')
