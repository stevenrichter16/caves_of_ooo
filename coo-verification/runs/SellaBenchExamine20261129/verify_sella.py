from collections import deque
from pathlib import Path
import json
import shutil
import time
from play_helpers import ROOT, await_ready, call, keys
from start import start
from verify_examine import capture, section

DIRECTIONS = [(0,-1,'UpArrow'),(-1,0,'LeftArrow'),(-1,-1,'Y'),(-1,1,'B'),(1,-1,'U'),(1,0,'RightArrow'),(0,1,'DownArrow'),(1,1,'N')]
GAME = 'c6079358f8fc4e4d83fd8416612932e3'


def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda state: not state['playing'] and state['root'] is None, 50)


def ordinary_walk():
    grid = call('grid')
    origin = (grid['x'], grid['y'])
    destination = (34,7)
    queue = deque([(origin, [])])
    seen = {origin}
    while queue:
        (x, y), path = queue.popleft()
        if (x, y) == destination:
            if path:
                keys(*path)
            return path
        for dx,dy,key in DIRECTIONS:
            target = (x+dx,y+dy)
            tx,ty = target
            if target in seen or ty < 0 or ty >= len(grid['rows']) or tx < 0 or tx >= len(grid['rows'][ty]):
                continue
            if grid['rows'][ty][tx] != '.':
                continue
            seen.add(target)
            queue.append((target,path+[key]))
    raise RuntimeError(('No dry approach to bench',origin))


def stable_capture(name):
    time.sleep(.85)
    capture(name)


def menu(name):
    keys('C','UpArrow')
    view = call('world-actions',name)
    assert view['mode']=='WorldActionMenuOpen' and view['target']=='18456', view
    return view


def examine(name):
    keys('X')
    view = call('read-ui',name)
    assert view['open'] and 'dressing bench' in view['title'],view
    return view


def units(state, blueprint, member='pack'):
    return sum(item['Count'] for item in state[member] if item['BlueprintName'] == blueprint)


def verify_missing_cord():
    start('fork-ready','missing-cord-fork','Overworld.15.7.0')
    before = call('sella-state','missing-cord-before')
    assert before['tick']==6950 and before['player'] == [34,7] and before['bench']['repaired'],before
    assert units(before,'SumpsievePad')==1 and units(before,'KnotflaxCord')==0 and before['playerDrams']==3, before
    view = menu('missing-cord-menu')
    blocked = next(row for row in view['rows'] if row['Display'].startswith('prepare dressing'))
    assert blocked['IsDisabled'] and 'Missing knotflax cord' in blocked['DisabledReason'] and blocked['Command'] != 'PrepareSoddenDressing',view
    stable_capture('02-missing-cord-menu.png')
    overview = examine('missing-cord-overview')
    visible = ' '.join(overview['lines'])
    assert all(phrase in visible for phrase in ('ordinary poison and bleeding together','2 drams','Missing knotflax cord')),overview
    assert 'bandage' not in visible and 'bitter-leaf' not in visible,overview
    stable_capture('01-missing-cord-overview.png')
    keys('Tab')
    details = call('read-ui','missing-cord-details')
    notes = section(details,'Use notes')
    assert notes['DetailsOnly'] and 'gas poison' in notes['Text'] and 'bandage' in notes['Text'],details
    assert section(details,'Description')['DetailsOnly'],details
    keys('Escape')
    assert call('read-ui','missing-cord-overview-return')['lines']==overview['lines']
    keys('Escape')
    menu('attempt-refused-menu')
    keys('P')
    assert call('sella-state','missing-cord-after')==before
    print('Missing cord in both readers, attempted prepare was free at',before['tick'],flush=True)


def clean_prepare():
    start('fork-braceable','sella-earned-fork','Overworld.15.7.0')
    arrived = call('sella-state','earned-supplies-arrival')
    assert not arrived['bench']['repaired'] and arrived['playerDrams']==5,arrived
    assert units(arrived,'SalvagedTimber')==4 and units(arrived,'KnotflaxCord')==1 and units(arrived,'SumpsievePad')==2,arrived
    path = ordinary_walk()
    (ROOT/'earned-approach.json').write_text(json.dumps(path)+'\n')
    before = call('sella-state','damaged-before-reading')
    assert before['player']==[34,7] and before['hp']==42,before
    view = menu('damaged-bench-menu')
    assert not any(row['Command']=='PrepareSoddenDressing' for row in view['rows']),view
    assert any('brace the dressing bench' in row['Display'] for row in view['rows']),view
    overview = examine('damaged-overview')
    visible = ' '.join(overview['lines'])
    assert 'NEEDS REPAIR' in visible and 'rough field haft' in visible, overview
    assert 'two stretches east' in section(overview,'How to use')['Text'],overview
    stable_capture('03-bracing-requirements.png')
    keys('Escape')
    assert call('sella-state','damaged-after-reading')==before

    menu('before-brace-menu')
    keys('R')
    repaired = call('sella-state','repaired-in-play')
    assert repaired['bench']['repaired'] and units(repaired,'SalvagedTimber')==2,repaired
    assert repaired['tick']==before['tick']+10 and repaired['playerDrams']==5,repaired
    ready = menu('stocked-ready-menu')
    assert any(row['Command']=='PrepareSoddenDressing' and not row['IsDisabled'] for row in ready['rows']),ready
    keys('P')
    earned = call('sella-state','dressing-earned')
    assert earned['tick']==repaired['tick']+10 and units(earned,'SoddenFieldDressing')==1,earned
    assert units(earned,'SumpsievePad')==1 and units(earned,'KnotflaxCord')==0,earned
    assert earned['playerDrams']==3 and earned['keeper']['drams']==2 and earned['hp']==42,earned
    stable_capture('04-prepared-in-play.png')
    keys('F5')
    receipt = json.loads((ROOT/'sella-earned-fork.json').read_text())['data']['result']
    target = Path(receipt['target'])
    archive = ROOT/'archive' / GAME
    archive.mkdir(parents=True, exist_ok=True)
    for name in ('Quick.sav.gz','Quick.json','Quick.sav.gz.bak','Quick.json.bak'):
        shutil.copyfile(target/name,archive/name)
    print('Ordinary bracing and paid dressing kept finite supplies at',earned['tick'],flush=True)
    return earned


if __name__=='__main__':
    try:
        verify_missing_cord()
    finally:
        stop()
    try:
        result=clean_prepare()
    finally:
        stop()
    try:
        start('fork-finished','finished-fork','Overworld.15.7.0')
        restored=call('sella-state','finished-continue')
        assert restored==result,(restored,result)
        print('Fresh Continue retained the dressing, payment, and exact owners at',restored['tick'],flush=True)
    finally:
        stop()
