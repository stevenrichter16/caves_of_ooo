from verify_examine import capture, section, select_pack_item
from caravan_helpers import *
from start import start


def inspect_pack(item_id, search, name):
    keys('I')
    view = call('pack-cursor')
    for _ in range(7):
        if view['panel'] == 1:
            break
        keys('Tab')
        view = call('pack-cursor')
    assert view['panel'] == 1, view
    keys('Slash', *[letter.upper() for letter in search], 'Enter')
    select_pack_item(item_id)
    for _ in range(3):
        try:
            keys('Enter')
        except RuntimeError:
            pass
        menu = call('pack-cursor', name + '-menu')
        if menu['actions']:
            break
    index = next(i for i, row in enumerate(menu['actions']) if row['command'] == 'examine_material')
    delta = index - menu['popupCursor']
    if delta:
        keys(*(['DownArrow' if delta > 0 else 'UpArrow'] * abs(delta)))
    for _ in range(3):
        try:
            keys('Enter')
        except RuntimeError:
            pass
        view = call('read-ui', name + '-overview')
        if view['open']:
            return view
    raise RuntimeError('Examine did not open')


def run():
    start('fork-archive', 'fork-receipt', 'Overworld.17.7.0')
    stock = call('field-layout', 'stocked-continue')
    assert stock['stock'] == [{'ID': '15191', 'BlueprintName': 'FireClay', 'stack': 1}], stock
    assert (stock['x'], stock['y']) == (41, 3), stock
    keys('C', 'LeftArrow')
    menu = call('world-actions', 'camp-box-menu')
    choose(menu, 'OpenContainer')
    container = call('pickup-state', 'camp-box-open')
    assert container['open'] and container['container'] == '15190', container
    index = next(i for i, row in enumerate(container['items']) if row['ID'] == '15191')
    delta = index - container['cursor']
    if delta:
        keys(*(['DownArrow' if delta > 0 else 'UpArrow'] * abs(delta)))
    keys('Enter')
    back_out()
    before = call('field-layout', 'before-reading')
    assert before['stock'] == [] and before['clayInPack'] and before['clayInPack'][0] == '15191', before

    overview = inspect_pack('15191', 'clay', '01-fire-clay')
    texts = ' '.join(overview['lines'])
    assert overview['open'] and overview['count'] == 1, overview
    assert 'Smother flames' in texts and "Missing oven builder's guide" in texts, overview
    assert 'Morrowfast' not in texts and 'Dense clay' not in texts, overview
    capture('02-fire-clay-overview.png')
    keys('Tab')
    details = call('read-ui', '02-fire-clay-details')
    assert section(details, 'Field use notes')['DetailsOnly'], details
    assert 'Morrowfast' in section(details, 'Field use notes')['Text'], details
    assert 'Dense clay' in section(details, 'Description')['Text'], details
    capture('03-fire-clay-details.png')
    keys('Escape')
    assert call('read-ui')['lines'] == overview['lines']
    keys('Escape', 'Escape')
    after = call('field-layout', 'after-reading')
    assert before == after, (before, after)
    print('Native fire clay overview, details, return and unchanged world at', after['tick'], flush=True)


if __name__ == '__main__':
    try:
        run()
    finally:
        if call('runtime-ready')['owned']:
            call('stop')
            await_ready(lambda state: not state['playing'] and state['root'] is None, 50)
