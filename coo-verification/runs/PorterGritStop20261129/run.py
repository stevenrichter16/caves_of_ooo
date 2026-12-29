"""Drive the normal Editor game title and keyboard using isolated retained saves."""
from argparse import ArgumentParser
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time

from play_helpers import ROOT, await_ready, call, keys

SOURCE = (ROOT.parent.parent / 'checkpoints/GleanersOneMeasure20261127/Carrying1060'
          / 'c6079358f8fc4e4d83fd8416612932e3')
SOURCE_FILES = {
    'Quick.sav.gz': '68e5a5a803cc8f3bb8db910788f8fb0dfc811eac1d638abaf510cb6172f926fe',
    'Quick.sav.gz.bak': 'e1c091ef3a59cd1077dae4c34bd37f6b1815f9fa176f612bf00b62586be6ca3a',
    'Quick.json.bak': '844e18679ea849c95d24012cc5c5deb43db3b7dcb28f29ac1180c00fe2a99fe7',
    'Quick.json': 'b909a7eede6c1106745fade614251ef6e3f5d126be36c518883724689cd86565',
}
DIRECTIONS = {(0, 0): 'Period', (-1, 0): 'LeftArrow', (1, 0): 'RightArrow', (0, -1): 'UpArrow',
              (0, 1): 'DownArrow', (-1, -1): 'Y', (1, -1): 'U', (-1, 1): 'B', (1, 1): 'N'}
CUSTODY = ('player', 'playerHp', 'marker', 'worker', 'workerHp', 'order', 'fare', 'box', 'cargo', 'shelf')
SAVED = CUSTODY + ('tick', 'px', 'py', 'wx', 'wy', 'phase', 'escrow', 'workerDram', 'playerDram',
                   'holder', 'shelfItems', 'supply', 'supplyOwner', 'supplyOrder', 'packGrit', 'grit', 'oil')


def write_json(path, body):
    path.write_text(json.dumps(body, indent=2) + '\n')


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def validate_archive(source, expected):
    source = source.resolve(strict=True)
    if not source.is_relative_to(ROOT.parent.parent.resolve()) or source.is_symlink():
        raise RuntimeError(f'Unsafe archive {source}')
    if not {'Quick.sav.gz', 'Quick.json'} <= set(expected) or set(expected) - set(SOURCE_FILES):
        raise RuntimeError(f'Archive file manifest is incomplete or unexpected: {source}')
    for name, value in expected.items():
        file = source / name
        if not file.is_file() or file.is_symlink() or digest(file) != value:
            raise RuntimeError(f'Archive pin mismatch: {file}')
    return source


def native_fork(source, expected, label):
    source = validate_archive(source, expected)
    code = (ROOT / 'fork-template.cs').read_text().replace('CHECKPOINT_PATH', json.dumps(str(source)))
    with tempfile.NamedTemporaryFile(mode='w', dir=ROOT, suffix='.cs') as script:
        script.write(code)
        script.flush()
        proc = subprocess.run([sys.executable, str(ROOT / 'native.py'), script.name],
                              text=True, capture_output=True, timeout=45, check=True)
    raw = json.loads(proc.stdout)
    write_json(ROOT / f'{label}-fork.json', raw)
    return raw['data']['result']


def enter_game(source, expected, label):
    fork = native_fork(source, expected, label)
    await_ready(lambda state: state['playing'] and state['owned'] and not state['compiling'], 48)
    call('focus')
    call('setup')
    call('input-playtest')
    for _ in range(20):
        try:
            title = call('boot-state', f'{label}-title')
        except RuntimeError:
            time.sleep(.25)
            continue
        if title['boot']:
            keys('C')
            break
        ready = call('runtime-ready', f'{label}-entry-state')
        if ready['player'] == '2699' and ready['zone'] == 'Overworld.11.10.0':
            break
        time.sleep(.25)
    else:
        raise RuntimeError(('The native Continue title did not appear', title, ready))
    for _ in range(8):
        if not call('boot-state')['boot']:
            break
        keys('Enter')
    await_ready(lambda state: state['player'] == '2699' and state['zone'] == 'Overworld.11.10.0', 50)
    return fork


def stop(label):
    state = call('runtime-ready')
    if not state['owned']:
        return
    call('stop', f'{label}-stop')
    await_ready(lambda current: not current['playing'] and current['root'] is None, 45)


def snap(label):
    screenshot = ROOT / 'screens/current.png'
    screenshot.unlink(missing_ok=True)
    call('capture')
    for _ in range(60):
        if screenshot.is_file() and screenshot.read_bytes().endswith(b'IEND\xaeB`\x82'):
            destination = screenshot.with_name(f'{label}.png')
            if destination.exists():
                raise FileExistsError(destination)
            screenshot.rename(destination)
            return
        time.sleep(.15)
    raise RuntimeError('Game screenshot did not finish')


def state(label):
    current = call('step-state', label)
    print(label, {k: current[k] for k in ('tick', 'phase', 'wx', 'wy', 'oil', 'grit', 'supply', 'holder')}, flush=True)
    return current


def matching(before, after, fields):
    changes = {key: (before[key], after[key]) for key in fields if before[key] != after[key]}
    if changes:
        raise AssertionError(changes)


def spotlight(predicate):
    shown = call('world-actions')
    candidates = [i for i, row in enumerate(shown['rows']) if not row['IsDisabled'] and predicate(row)]
    assert shown['open'] and len(candidates) == 1, shown
    offset = candidates[0] - shown['cursor']
    if offset:
        keys(*[('DownArrow' if offset > 0 else 'UpArrow')] * abs(offset))
    shown = call('world-actions')
    assert shown['cursor'] == candidates[0] and predicate(shown['rows'][shown['cursor']]), shown
    return shown


def offer(before, label, screenshot=None):
    delta = (before['mx'] - before['px'], before['my'] - before['py'])
    assert delta in DIRECTIONS and before['mode'] == 'Normal', before
    keys('C', DIRECTIONS[delta])
    shown = call('world-actions')
    if shown['picker']:
        spotlight(lambda row: row['Command'].endswith(before['marker']))
        keys('Enter')
    shown = spotlight(lambda row: row['display'] == 'leave one grit for this delivery')
    assert shown['target'] == before['marker'], shown
    call('world-actions', f'{label}-offer')
    if screenshot:
        snap(screenshot)
    keys('Enter')
    after = state(f'{label}-staged')
    matching(before, after, CUSTODY + ('tick', 'wx', 'wy', 'phase', 'oil', 'grit', 'holder', 'escrow', 'workerDram', 'playerDram'))
    assert len(before['packGrit']) == 1 and before['packGrit'][0]['count'] == 1, before
    assert after['packGrit'] == [] and after['supply'] == [{'id': before['packGrit'][0]['id'], 'blueprint': 'CoarseGrit',
                                                          'count': 1, 'holder': before['marker']}], after
    assert after['supplyOwner'] == before['player'] and after['supplyOrder'] == before['order'], after
    return after


def save_and_archive(fork, current, label, fork_label):
    metadata = Path(fork['target']) / 'Quick.json'
    before = metadata.read_bytes()
    keys('F5')
    for _ in range(45):
        try:
            after = metadata.read_bytes()
            if after != before and json.loads(after)['Turn'] == current['tick']:
                break
        except (OSError, KeyError, json.JSONDecodeError):
            pass
        time.sleep(.2)
    else:
        raise RuntimeError(f'Save did not update at tick {current["tick"]}: {metadata}')
    output = subprocess.run([sys.executable, str(ROOT / 'archive.py'), label, f'{fork_label}-fork.json'],
                            check=True, capture_output=True, text=True, timeout=25)
    return json.loads(output.stdout)


def finish_delivery(initial, label, screenshot=None):
    last = initial
    for part in range(6):
        if last['phase'] == 'Delivered':
            break
        assert last['phase'] == 'Carrying', last
        keys(*['Period'] * 6)
        last = state(f'{label}-delivery-{part + 1}')
    assert last['phase'] == 'Delivered' and last['holder'] == initial['shelf'], last
    assert last['shelfItems'] == [initial['box']] and last['escrow'] == 0, last
    assert last['workerDram'] == initial['workerDram'] + initial['escrow'], last
    assert last['playerDram'] == initial['playerDram'], last
    matching(initial, last, CUSTODY)
    if screenshot:
        snap(screenshot)
    return last


def run(branch):
    start_label = f'{branch}-start'
    first = enter_game(SOURCE, SOURCE_FILES, start_label)
    probe = call('route-probe', f'{branch}-earned')
    assert probe['tick'] == 1060 and probe['worker'] == probe['custody'] == '2697', probe
    if branch == 'dry':
        call('stage-dry', f'{branch}-fixture')
    else:
        call('stage-film', f'{branch}-fixture')
    before = state(f'{branch}-before')
    assert before['phase'] == 'Carrying' and before['holder'] == before['worker'], before
    assert (before['wx'], before['wy']) == (28, 20) and before['grit'] == 0, before
    if branch == 'control':
        keys('Period')
        blocked = state('control-blocked')
        matching(before, blocked, CUSTODY + ('wx', 'wy', 'phase', 'escrow', 'holder', 'packGrit', 'supply'))
        assert blocked['tick'] == 1070 and blocked['oil'] == 39 and blocked['grit'] == 0 and 'blocked' in blocked['note'].lower(), blocked
        return

    authorized = offer(before, branch, '01-offer' if branch == 'authorized' else None)
    if branch == 'dry':
        keys('Period')
        passed = state('dry-passed')
        assert (passed['wx'], passed['wy']) == (27, 20) and passed['grit'] == 0, passed
        matching(authorized, passed, CUSTODY + ('supply', 'escrow', 'holder'))
        delivered = finish_delivery(passed, 'dry')
        assert delivered['supply'] == authorized['supply'], delivered
        return

    staged = save_and_archive(first, authorized, 'Authorized1060', start_label)
    stop('authorized-before-use')
    before_use_label = 'authorized-reload'
    second = enter_game(Path(staged['archive']), staged['files'], before_use_label)
    fresh = state('authorized-fresh-before-use')
    matching(authorized, fresh, SAVED)
    keys('Period')
    used = state('authorized-used')
    matching(fresh, used, CUSTODY + ('wx', 'wy', 'phase', 'escrow', 'holder', 'packGrit', 'workerDram', 'playerDram'))
    assert used['tick'] == 1070 and used['oil'] == 39 and used['grit'] > 0 and not used['supply'], used
    assert any('scatters it on the slick ground' in line for line in used['log']), used
    snap('02-porter-used-grit')
    used_archive = save_and_archive(second, used, 'Used1070', before_use_label)
    stop('authorized-after-use')
    after_use_label = 'authorized-used-reload'
    third = enter_game(Path(used_archive['archive']), used_archive['files'], after_use_label)
    fresh_used = state('authorized-fresh-after-use')
    matching(used, fresh_used, SAVED)
    keys('Period')
    passed = state('authorized-crossed')
    assert (passed['wx'], passed['wy']) == (27, 20) and not passed['supply'] and passed['grit'] > 0, passed
    matching(fresh_used, passed, CUSTODY + ('phase', 'escrow', 'holder', 'packGrit', 'workerDram', 'playerDram'))
    snap('03-crossed-after-continue')
    delivered = finish_delivery(passed, 'authorized', '04-delivered')
    save_and_archive(third, delivered, 'Delivered', after_use_label)


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument('branch', choices=('control', 'authorized', 'dry', 'all', 'stop'))
    args = parser.parse_args()
    if args.branch == 'stop':
        stop('manual-cleanup')
        return
    branches = ('control', 'authorized', 'dry') if args.branch == 'all' else (args.branch,)
    for branch in branches:
        if (ROOT / f'{branch}-start-fork.json').exists():
            raise FileExistsError(f'Preserve or rename the earlier {branch} artifacts before replaying it.')
        start = call('final-environment', f'{branch}-environment-before')
        assert not start['changing'] and not start['sceneDirty'] and not start['saveRoot'], start
        failure = None
        try:
            run(branch)
        except Exception as error:
            failure = error
            raise
        finally:
            try:
                stop(f'{branch}-end')
                end = call('final-environment', f'{branch}-environment-after')
                assert start == end, (start, end)
                validate_archive(SOURCE, SOURCE_FILES)
            except Exception as cleanup_error:
                if failure is None:
                    raise
                print(f'Cleanup also failed: {cleanup_error}', file=sys.stderr)


if __name__ == '__main__':
    main()
