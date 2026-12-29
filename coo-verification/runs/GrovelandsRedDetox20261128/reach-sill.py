from play_helpers import call, keys
from walk import walk

start = call('detox-state', 'fen-before-departure')
assert start['zone'] == 'Overworld.0.8.0' and sum(i['count'] for i in start['items'] if i['bp'] == 'GroveRed') == 2, start
keys('LeftShift+Comma')
atlas = call('current', 'atlas-from-fen')
assert atlas['zone'] == 'WorldMap' and (atlas['x'], atlas['y']) == (30, 11), atlas
keys(*(['RightArrow'] * 5))
at = call('current', 'atlas-mid-route')
assert at['zone'] == 'WorldMap' and (at['x'], at['y']) == (35, 11), at
keys(*(['RightArrow'] * 5 + ['DownArrow'] * 2))
at = call('current', 'atlas-at-sill')
assert at['zone'] == 'WorldMap' and (at['x'], at['y']) == (40, 13), at
keys('LeftShift+Period')
arrived = call('detox-state', 'sill-arrival')
assert arrived['zone'] == 'Overworld.10.10.0', arrived
if not arrived['nearStill'] or max(abs(arrived['x'] - 41), abs(arrived['y'] - 12)) > 1:
    walk(41, 13, 'sill-walk-to-still')
ready = call('detox-state', 'sill-still-ready')
assert ready['nearStill'] and max(abs(ready['x'] - 41), abs(ready['y'] - 12)) <= 1, ready
assert any(e['ID'] == '7412' and (e['x'], e['y']) == (41, 12) for e in ready['focus']), ready
print('Reached original alchemy still', {k: ready[k] for k in ('x', 'y', 'tick', 'hp')}, flush=True)
