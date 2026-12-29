"""Replay the earned Morrowfast west-bank sale through the normal game UI."""
from argparse import ArgumentParser
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import time

from play_helpers import ROOT, await_ready, call, keys

POST = 'morrowfast-west-bank-produce'
ZONE = 'Overworld.3.6.0'
SOURCE = ROOT.parent / 'RouteCrossingSurvey20261129/archives/TownArrival880/c6079358f8fc4e4d83fd8416612932e3'
SOURCE_FILES = {
    'Quick.sav.gz': '09da59d7b87071c9bfaef072ba5dcfb32920973d456af66fe1b860a71939c45b',
    'Quick.sav.gz.bak': 'aca9dd7d658b4e8f1534d3980dfda55fe8feb2f0d5b2aa1c983f1834c365ff91',
    'Quick.json.bak': 'ebc2ced75001ebb075c73aa717fe50aa72f63f8bb6978112e68a1750b49bf6c0',
    'Quick.json': 'e8d7ad60a21fc2f97b4bbde95f06f56b76db8d16ef7988b8f1b97e9ba7c23c9b',
}
DIRECTIONS = {(-1, 0): 'LeftArrow', (1, 0): 'RightArrow', (0, -1): 'UpArrow', (0, 1): 'DownArrow',
              (-1, -1): 'Y', (1, -1): 'U', (-1, 1): 'B', (1, 1): 'N'}
SAVED = ('tick', 'zone', 'player', 'px', 'py', 'hp', 'drams', 'post', 'mx', 'my', 'buyer',
         'budget', 'paidSeller', 'received', 'crops', 'stock')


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
        if ready['player'] == '2699' and ready['zone'] == ZONE:
            break
        time.sleep(.25)
    else:
        raise RuntimeError(('The native Continue title did not appear', title, ready))
    for _ in range(8):
        if not call('boot-state')['boot']:
            break
        keys('Enter')
    await_ready(lambda state: state['player'] == '2699' and state['zone'] == ZONE, 50)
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
    current = call('sale-state', label)
    print(label, {k: current[k] for k in ('tick', 'px', 'py', 'drams', 'budget', 'crops', 'stock')}, flush=True)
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


def check_start(initial):
    assert initial['zone'] == ZONE and initial['player'] == '2699' and initial['tick'] == 880, initial
    assert (initial['px'], initial['py'], initial['hp']) == (0, 22, 40), initial
    assert initial['post'] == POST and (initial['mx'], initial['my']) == (22, 14), initial
    assert initial['buyer'] == 'morrowfast-owner:western-shopkeeper', initial
    assert initial['budget'] == 8 and initial['paidSeller'] is None and initial['received'] is None, initial
    assert initial['stock'] == [] and initial['receipts'] == [], initial
    assert {row['id']: (row['blueprint'], row['count'], row['holder']) for row in initial['crops']} == {
        '7204': ('Hearthbulb', 2, '2699'), '7206': ('HearthbulbSeed', 1, '2699')}, initial


def walk(initial):
    route = call('walk-to-post', 'ordinary-approach')
    assert (route['X'], route['Y']) == (0, 22) and 0 < len(route['path']) <= 32, route
    x, y = route['X'], route['Y']
    for offset in range(0, len(route['path']), 6):
        batch = route['path'][offset:offset + 6]
        keys(*(DIRECTIONS[(step['dx'], step['dy'])] for step in batch))
        x += sum(step['dx'] for step in batch)
        y += sum(step['dy'] for step in batch)
        current = state(f'walk-{offset // 6 + 1}')
        assert (current['px'], current['py']) == (x, y), current
        matching(initial, current, ('zone', 'player', 'hp', 'drams', 'crops', 'post', 'buyer', 'budget', 'stock'))
    assert (x, y) == (21, 14), current
    return current


def open_post():
    keys('C', 'RightArrow')
    shown = call('world-actions')
    if shown['picker']:
        spotlight(lambda row: row['Command'].endswith(POST))
        keys('Enter')
        shown = call('world-actions')
    assert shown['open'] and shown['target'] == POST, shown
    return shown


def confirm_sale(before):
    open_post()
    shown = spotlight(lambda row: row['display'] == 'sell one hearthbulb (8 drams)')
    assert shown['target'] == POST, shown
    call('world-actions', 'offer')
    snap('01-sale-offer')
    keys('Enter')
    after = state('sale-result')
    matching(before, after, ('zone', 'player', 'px', 'py', 'hp', 'post', 'mx', 'my', 'buyer'))
    assert after['tick'] == before['tick'] + 10 and after['drams'] == before['drams'] + 8, after
    assert after['budget'] == 0 and after['paidSeller'] == before['player'] and after['received'], after
    assert {row['id']: (row['blueprint'], row['count'], row['holder']) for row in after['crops']} == {
        '7204': ('Hearthbulb', 1, '2699'), '7206': ('HearthbulbSeed', 1, '2699')}, after
    assert after['received'] not in ('7204', '7206'), after
    assert after['stock'] == [{'id': after['received'], 'blueprint': 'Hearthbulb', 'count': 1,
                              'holder': POST, 'ground': None}], after
    assert any('receive 8 drams' in line for line in after['log']), after
    if after['receipts']:
        assert len(after['receipts']) == 1, after
        receipt = after['receipts'][0]
        assert receipt['ActorId'] == before['player'] and receipt['TargetId'] == POST, receipt
        assert json.loads(receipt['PayloadJson']) == {'item': after['received'], 'drams': 8}, receipt
    snap('02-sale-result')
    return after


def run():
    first = enter_game(SOURCE, SOURCE_FILES, 'earned')
    initial = state('earned-arrival')
    check_start(initial)
    walk(initial)
    before = state('before-sale')
    save_and_archive(first, before, 'BeforeSale', 'earned')
    after = confirm_sale(before)
    paid = save_and_archive(first, after, 'PaidSale', 'earned')
    stop('before-continue')
    enter_game(Path(paid['archive']), paid['files'], 'paid')
    fresh = state('after-continue')
    matching(after, fresh, SAVED)
    shown = open_post()
    assert not any(not row['IsDisabled'] and row['display'].startswith('sell one hearthbulb') for row in shown['rows']), shown
    assert any('order is filled' in line for line in shown['status']), shown
    call('world-actions', 'filled-post-after-continue')
    snap('03-filled-order-after-continue')
    keys('Escape')
    matching(fresh, state('closed-reader-after-continue'), SAVED)


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument('action', nargs='?', default='play', choices=('play', 'stop'))
    args = parser.parse_args()
    if args.action == 'stop':
        stop('manual-cleanup')
        return
    if (ROOT / 'earned-fork.json').exists():
        raise FileExistsError('Preserve the earlier attempt before replaying it.')
    start = call('final-environment', 'environment-before')
    assert not start['changing'] and not start['sceneDirty'] and not start['saveRoot'], start
    failure = None
    try:
        run()
    except Exception as error:
        failure = error
        raise
    finally:
        try:
            stop('cleanup')
            end = call('final-environment', 'environment-after')
            assert start == end, (start, end)
            validate_archive(SOURCE, SOURCE_FILES)
        except Exception as cleanup_error:
            if failure is None:
                raise
            print(f'Cleanup also failed: {cleanup_error}', file=sys.stderr)


if __name__ == '__main__':
    main()
