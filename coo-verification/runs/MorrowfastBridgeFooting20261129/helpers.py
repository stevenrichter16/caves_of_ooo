"""Native keys, private save forks and observer-only reads for the route journal."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time

from play_helpers import ROOT, await_ready, call, keys

SURVEY = ROOT.with_name('RouteCrossingSurvey20261129')
SOURCE_PINS = {Path(file): value for file, value in json.loads((SURVEY / 'source-pins.json').read_text()).items()}
SOURCE = next(iter(SOURCE_PINS)).parent
DIRECTIONS = {(-1, 0): 'LeftArrow', (1, 0): 'RightArrow', (0, -1): 'UpArrow', (0, 1): 'DownArrow',
              (-1, -1): 'Y', (1, -1): 'U', (-1, 1): 'B', (1, 1): 'N'}

def native_fork(source, expected, label):
    for name, pin in expected.items():
        assert hashlib.sha256((source / name).read_bytes()).hexdigest() == pin, name
    code = (ROOT / 'fork-template.cs').read_text().replace('CHECKPOINT_PATH', json.dumps(str(source)))
    with tempfile.NamedTemporaryFile(mode='w', dir=ROOT, suffix='.cs') as script:
        script.write(code)
        script.flush()
        proc = subprocess.run([sys.executable, str(ROOT / 'native.py'), script.name],
                              text=True, capture_output=True, timeout=45)
        if proc.returncode: raise RuntimeError((proc.stdout, proc.stderr[-2500:]))
    raw = json.loads(proc.stdout)
    (ROOT / f'{label}-fork.json').write_text(json.dumps(raw, indent=2) + '\n')

def enter_game(source, expected, zone, label):
    print('Opening private Continue', label, flush=True)
    native_fork(source, expected, label)
    await_ready(lambda s: s['playing'] and s['owned'] and not s['compiling'], 30)
    call('focus')
    call('setup')
    call('input-playtest')
    for _ in range(18):
        title = call('boot-state', f'{label}-title')
        if title['boot']:
            try:
                keys('C')
                break
            except RuntimeError:
                ready=call('runtime-ready')
                if ready['zone']==zone: break
                time.sleep(.35)
                continue
        time.sleep(.3)
    else:
        raise RuntimeError(('The native Continue title did not appear', title))
    await_ready(lambda s: s['owned'] and s['zone'] == zone, 35)

def stop(label):
    state = call('runtime-ready')
    if not state['owned']:
        return
    call('stop', f'{label}-stop')
    await_ready(lambda s: not s['playing'] and s['root'] is None, 20)

def snap(label):
    if (ROOT / 'screens' / (label + '.png')).is_file(): return
    screenshot = ROOT / 'screens/current.png'
    screenshot.unlink(missing_ok=True)
    call('capture')
    for _ in range(40):
        if screenshot.is_file() and screenshot.read_bytes().endswith(b'IEND\xaeB`\x82'):
            screenshot.rename(screenshot.with_name(f'{label}.png'))
            return
        time.sleep(.1)
    raise RuntimeError('ScreenCapture did not settle')

def route(label):
    return call('route-state', label)

def choose(row):
    menu = call('world-actions')
    assert menu['open'], menu
    idx = next(i for i, action in enumerate(menu['rows']) if action['display'] == row)
    direction = 'DownArrow' if idx >= menu['cursor'] else 'UpArrow'
    keys(*([direction] * abs(idx - menu['cursor']) + ['Enter']))

def archive(label, receipt, tick):
    source = json.loads((ROOT / receipt).read_text())['data']['result']['target']
    source = Path(source)
    for _ in range(25):
        if json.loads((source / 'Quick.json').read_text())['Turn'] == tick:
            break
        time.sleep(.2)
    else:
        raise RuntimeError('Expected quicksave did not settle')
    data = subprocess.run([sys.executable, str(ROOT / 'archive.py'), label, receipt],
                          text=True, check=True, capture_output=True, timeout=20)
    return json.loads(data.stdout)

def movement(directions):
    for ix in range(0, len(directions), 10):
        keys(*[DIRECTIONS[(step['dx'], step['dy'])] for step in directions[ix:ix+10]])

def main():
    before = call('final-environment', 'environment-before')
    assert not before['playing'] and before['saveRoot'] is None
    enter_game(SOURCE, {file.name: pin for file, pin in SOURCE_PINS.items()}, 'Overworld.2.6.0', 'field')
    field = route('00-field')
    assert (field['X'], field['Y'], field['tick']) == (59, 11, 560) and field['draft'] is None, field
    keys('RightArrow', 'RightArrow', 'C', 'RightArrow')
    crop = call('world-actions')
    if crop['picker']:
        target = next(row for row in crop['rows'] if row['Command'] == 'PickTarget:7191')
        choose(target['display'])
    choose('gather into pack')
    harvest = route('01-earned-harvest')
    assert (harvest['X'], harvest['Y']) == (61, 11) and [item['count'] for item in harvest['pack']] == [2, 1], harvest
    keys('F4')
    choose('Start recording here')
    start = route('02-recording')
    assert start['tick'] == harvest['tick'] and len(start['draft']['points']) == 1, start
    route_survey = json.loads((SURVEY / 'harvest.json').read_text())['data']['result']
    steps = next(row['steps'] for row in route_survey['exits'] if row['Y'] == 22)
    movement(steps[:10])
    bend = route('03-bend')
    keys('F4')
    choose('Mark this visit as required')
    marked = route('04-waypoint')
    assert marked['tick'] == bend['tick'] and marked['draft']['points'][-1]['Required'], marked
    movement(steps[10:])
    edge = route('05-field-edge')
    assert (edge['X'], edge['Y']) == (79,22), edge
    keys('RightArrow')
    await_ready(lambda s:s['zone']=='Overworld.3.6.0', 18)
    arrival = route('06-crossing')
    assert (arrival['X'], arrival['Y']) == (0,22) and arrival['draft']['points'][-1]['kind'] == 'Crossing', arrival
    assert not any(p['kind']=='Gap' for p in arrival['draft']['points']),arrival
    print('Crossed with the marked draft at tick', arrival['tick'], flush=True)
    keys('F4')
    choose('Review recording')
    snap('01-crossing-and-required-stop')
    keys('Escape')
    draft_archive = archive('DraftAtCrossing', 'field-fork.json', arrival['tick'] - 10)
    stop('field')
    enter_game(Path(draft_archive['archive']), draft_archive['files'], 'Overworld.3.6.0', 'town')
    fresh = route('07-fresh-draft')
    assert fresh['tick'] == arrival['tick'] - 10 and fresh['draft'] == arrival['draft'] and fresh['pack'] == arrival['pack'], fresh
    movement(call('walk-to-post')['path'])
    post = route('08-west-bank')
    assert (post['X'], post['Y']) == (21,14) and post['pack']==harvest['pack'], post
    keys('F4')
    choose('Finish and name this route')
    keys(*[('Space' if c==' ' else c.upper()) for c in 'west bank'])
    snap('02-name-the-route')
    keys('Enter')
    saved = route('09-saved')
    assert saved['tick'] == post['tick'] and not saved['draft'] and saved['saved'][0]['Name']=='west bank', saved
    assert saved['saved'][0]['points']==post['draft']['points'], saved
    keys('F5')
    saved_archive=archive('NamedWestBankRoute', 'town-fork.json', saved['tick'])
    stop('town')
    enter_game(Path(saved_archive['archive']), saved_archive['files'], 'Overworld.3.6.0', 'named')
    continued = route('10-fresh-saved')
    assert continued['saved']==saved['saved'] and continued['pack']==saved['pack'], continued
    keys('F4')
    choose('west bank')
    choose('Review this walk')
    final = route('11-saved-reader')
    assert 'Gap in walk' not in final['reader'] and 'Required stop' in final['reader'], final
    snap('03-named-route-after-continue')
    print('Verified native recorded route with', len(continued['saved'][0]['points']), 'points', flush=True)
    return before

if __name__=='__main__':
    try:
        before = main()
    finally:
        stop('cleanup')
        after = call('final-environment', 'environment-after')
        print('Editor isolated save override released:', after['saveRoot'] is None, flush=True)
