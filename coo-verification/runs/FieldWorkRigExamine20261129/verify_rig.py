import sys
import time
from play_helpers import await_ready, call, keys
from start import start
from verify_examine import capture, section


def stop():
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda state: not state['playing'] and state['root'] is None, 50)


def read(checkpoint, repaired):
    scenario = 'repaired' if repaired else 'damaged'
    start(checkpoint, f'{scenario}-fork')
    original = call('paid-state', f'{scenario}-continued')
    assert original['rig'] == {'ID': '15864', 'repaired': repaired}, original
    if original['player'] == [54, 6]:
        keys('UpArrow', 'U')
    before = call('paid-state', f'{scenario}-before-reading')
    assert before['player'] == [55, 4], before

    keys('C', 'N')
    menu = call('world-actions', f'{scenario}-action-menu')
    commands = {row['Command'] for row in menu['rows']}
    assert ('CraftKit' in commands) == repaired, list(commands)
    assert (any(command and command.startswith('Repair') for command in commands)) != repaired, list(commands)
    keys('X')
    overview = call('read-ui', f'{scenario}-overview')
    visible = ' '.join(overview['lines'])
    assert overview['open'] and overview['title'] == 'field work rig', overview
    assert overview['page'] == 0 and 'make hand pump' not in visible and 'weathered plate' not in visible, overview
    assert 'Costs' in visible or 'COST AND LIMITS' in visible.upper() or 'clay stays spent' in visible, overview
    if repaired:
        assert overview['count'] == 1 and 'ready to use' in visible.lower() and 'Press C' in visible, overview
        capture('01-ready-overview.png')
    else:
        assert 'needs repair' in visible.lower() and 'prepared lining clay' in visible, overview
        assert 'After repair' in visible, overview
        time.sleep(0.9)
        capture('03-repair-overview.png')

    keys('Tab')
    details = call('read-ui', f'{scenario}-details')
    assert section(details, 'Description')['DetailsOnly'] and section(details, 'Use notes')['DetailsOnly'], details
    assert 'weathered plate' in section(details, 'Description')['Text'], details
    assert 'Crafting → Forge for batches' in section(details, 'Use notes')['Text'], details
    assert '2 fire clay + 2 leather binding' in section(details, 'Use notes')['Text'], details
    if repaired:
        capture('02-optional-details.png')
    keys('Escape')
    assert call('read-ui', f'{scenario}-overview-restored')['lines'] == overview['lines']
    keys('Escape', 'Escape')
    after = call('paid-state', f'{scenario}-after-reading')
    assert all(after[key] == value for key, value in before.items() if key != 'log'), (before, after)
    print(scenario, 'rig 15864', 'overview count', overview['count'], 'unchanged tick', after['tick'], flush=True)


if __name__ == '__main__':
    scenarios = [('fork-delivered', False)] if sys.argv[1:] == ['damaged'] else [('fork-repaired', True), ('fork-delivered', False)]
    for checkpoint, repaired in scenarios:
        try:
            read(checkpoint, repaired)
        finally:
            stop()
