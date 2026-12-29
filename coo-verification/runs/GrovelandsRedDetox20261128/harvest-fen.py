from caravan_helpers import back_out, call, choose, keep, keys
from caravan_media import snap

start = call('detox-state', 'fen-start')
assert (start['zone'], start['x'], start['y'], start['tick']) == ('Overworld.0.8.0', 40, 12, 4020), start
assert not any(item['bp'] == 'GroveRed' for item in start['items']), start
keys('DownArrow', 'DownArrow', 'DownArrow')
approach = call('detox-state', 'fen-before-harvest')
assert (approach['x'], approach['y']) == (40, 15), approach
assert any(e['ID'] == '51714' and (e['x'], e['y'], e['visible'], e['spent']) == (41, 15, True, False) for e in approach['focus']), approach
keys('C')
assert call('current')['mode'] == 'AwaitingTalkDirection'
keys('RightArrow')
menu = call('world-actions', 'fen-harvest-actions')
if not any(row['Command'] == 'Harvest' for row in menu['rows']):
    if any(row['Command'] == 'PickCell' for row in menu['rows']):
        choose(menu, 'PickCell')
        menu = call('world-actions', 'fen-harvest-picker')
    choose(menu, 'PickTarget:51714')
    menu = call('world-actions', 'fen-harvest-selected')
assert any(row['Command'] == 'Harvest' and not row['IsDisabled'] for row in menu['rows']), menu
snap('01-fen-harvest')
choose(menu, 'Harvest')
back_out()
after = call('detox-state', 'fen-after-harvest')
assert not any(e['ID'] == '51714' for e in after['focus']), after
raw = [item for item in after['items'] if item['bp'] == 'GroveRed']
assert sum(item['count'] for item in raw) == 2, after
assert after['tick'] == approach['tick'] + 10, after
keep('FenHarvest')
print('Ordinary Fen harvest', raw, flush=True)
