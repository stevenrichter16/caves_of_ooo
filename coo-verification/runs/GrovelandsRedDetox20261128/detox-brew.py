import sys

from caravan_helpers import back_out, call, keep, keys
from caravan_media import snap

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

start = call('detox-state', 'sill-detox-before')
assert start['zone'] == 'Overworld.10.10.0' and start['nearStill'], start
raw = matching(start, 'GroveRed')
assert len(raw) == 1 and raw[0]['count'] == 2, raw
raw_id = raw[0]['id']
old_brews = {item['id'] for item in matching(start, 'BrewedTonic')}

recipes = open_tab('P', 'Recipes')
selected = select(recipes, lambda r: r['command'] == 'PrepareRecipe|detox_grove_red' and r['id'] == raw_id, 'sill-detox-selection')
row = selected['rows'][selected['cursor']]
assert row['disabled'] is False and selected['tick'] == start['tick'], row
snap('02-still-detox-preview')
keys('Enter')
back_out()
prepared = call('detox-state', 'sill-detox-paid')
pulp = matching(prepared, 'CleansedGrovePulp')
remaining = matching(prepared, 'GroveRed')
assert len(pulp) == 1 and pulp[0]['count'] == 1 and pulp[0]['reagent'] == 'vital:2', prepared
assert len(remaining) == 1 and (remaining[0]['id'], remaining[0]['count']) == (raw_id, 1), prepared
assert prepared['tick'] == start['tick'] + 10, prepared
keep('DetoxPaid')

brew = open_tab('B', 'Brew')
select(brew, lambda row: row['id'] == pulp[0]['id'], 'clean-brew-selection')
keys('Space')
quote = call('brewing-view', 'clean-brew-preview')
assert quote['preview']['IsValid'] and 'healing' in (quote['preview']['Properties'] or '').lower(), quote
snap('03-cleansed-brew-preview')
keys('Enter')
back_out()
made = call('detox-state', 'clean-brew-paid')
new_brews = [item for item in matching(made, 'BrewedTonic') if item['id'] not in old_brews]
assert len(new_brews) == 1 and new_brews[0]['healing'] == '2d4', made
assert not matching(made, 'CleansedGrovePulp') and matching(made, 'GroveRed') == remaining, made
keep('CleansedTonic')
print('Earned', new_brews[0], 'from one paid raw unit and the exact cleansed pulp.', flush=True)

if '--raw-preview' in sys.argv:
    brew = open_tab('B', 'Brew')
    select(brew, lambda row: row['id'] == raw_id, 'raw-brew-selection')
    keys('Space')
    quote = call('brewing-view', 'raw-brew-preview')
    properties = (quote['preview']['Properties'] or '').lower()
    assert quote['preview']['IsValid'] and 'healing' not in properties, quote
    snap('04-raw-brew-preview')
    back_out()
    after = call('detox-state', 'after-unpaid-raw-preview')
    assert after['items'] == made['items'] and after['tick'] == made['tick'], after
