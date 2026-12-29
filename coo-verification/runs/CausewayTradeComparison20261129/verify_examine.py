import shutil
import time
from caravan_helpers import *
from start import start


def capture(name):
    current = ROOT / 'screens/current.png'
    current.unlink(missing_ok=True)
    call('capture')
    for _ in range(25):
        time.sleep(0.14)
        if current.exists() and current.stat().st_size > 0:
            time.sleep(0.15)
            shutil.copyfile(current, ROOT / 'screens' / name)
            return
    raise RuntimeError('Screenshot unavailable')


def section(document, heading):
    return next(entry for entry in document['sections'] if entry['Heading'] == heading)


def select_pack_item(item_id):
    cursor = call('pack-cursor')
    index = next(i for i, row in enumerate(cursor['rows']) if row['id'] == item_id)
    delta = index - cursor['cursor']
    if delta != 0:
        keys(*(['DownArrow' if delta > 0 else 'UpArrow'] * abs(delta)))
    view = call('pack-cursor', 'flask-selected')
    assert view['rows'][view['cursor']]['id'] == item_id, view


def run():
    start('fork-archive', 'fork-receipt', 'Overworld.19.7.0')
    before = call('field-state', 'before')
    keys('C', 'Y', 'X')
    intake = call('read-ui', 'intake-overview')
    guide = section(intake, 'How to use')['Text']
    assert intake['open'] and intake['title'] == 'braced pump intake', intake
    assert 'Press C, then choose the intake' in guide and '20 units' in guide and 'compatible flask' in guide, intake
    assert intake['count'] == 1, intake
    assert 'pack up camp' not in guide.lower(), intake
    capture('01-braced-intake-overview.png')
    keys('Tab')
    details = call('read-ui', 'intake-details')
    assert '[Tab] Overview' in details['footer'], details
    assert 'south 6/6' in ' '.join(details['lines']), details
    capture('02-braced-intake-details.png')
    keys('Escape')
    assert call('read-ui')['lines'] == intake['lines']
    keys('Escape')
    print('Native intake overview, direction step and optional details', intake['tick'], flush=True)

    keys('I')
    view = call('pack-cursor')
    for _ in range(5):
        if view['panel'] == 1:
            break
        keys('Tab')
        view = call('pack-cursor')
    assert view['panel'] == 1, view
    keys('Slash', 'F', 'L', 'A', 'S', 'K', 'Enter')
    select_pack_item('9873')
    capture('03-empty-flask-pack.png')
    keys('F1')
    flask = call('read-ui', 'flask-details')
    flask_guide = section(flask, 'How to use')['Text']
    assert 'Empty. Holds 12 units' in flask_guide and 'Pour or Pour one' in flask_guide, flask
    assert 'refuel an unlit torch' not in flask_guide and 'Rinse acid' not in flask_guide, flask
    assert 'conducts electricity' in section(flask, 'Use notes')['Text'], flask
    keys('Escape', 'Escape')
    after = call('field-state', 'after')
    assert all(after[key] == value for key, value in before.items() if key != 'log'), (before, after)
    print('Native empty flask overview and details. Exact world and pack matched at', after['tick'], flush=True)


if __name__ == '__main__':
    try:
        run()
    finally:
        if call('runtime-ready')['owned']:
            call('stop')
            await_ready(lambda state: not state['playing'] and state['root'] is None, 50)
