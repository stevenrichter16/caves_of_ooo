from caravan_helpers import back_out, call, keys

def open_tab(shortcut, mode):
    current = call('current')
    if current['mode'] == 'Normal':
        keys('I')
    for _ in range(7):
        view = call('brewing-view')
        if view['panel'] == 4:
            break
        keys('Tab')
    else:
        raise RuntimeError('Ordinary inventory did not reach Crafting')
    if view['subtab'] != mode:
        keys(shortcut)
    view = call('brewing-view')
    assert view['panel'] == 4 and view['subtab'] == mode, view
    return view

def select(view, predicate, receipt):
    options = [i for i, row in enumerate(view['rows']) if not row['header']]
    matches = [i for i in options if predicate(view['rows'][i])]
    assert len(matches) == 1 and view['cursor'] in options, (receipt, matches, view)
    target = matches[0]
    delta = options.index(target) - options.index(view['cursor'])
    if delta:
        keys(*(['DownArrow' if delta > 0 else 'UpArrow'] * abs(delta)))
    moved = call('brewing-view', receipt)
    assert moved['cursor'] == target and predicate(moved['rows'][target]), moved
    return moved

def matching(state, blueprint):
    return [item for item in state['items'] if item['bp'] == blueprint]

