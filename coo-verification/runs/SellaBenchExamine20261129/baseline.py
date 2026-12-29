from play_helpers import await_ready, call, keys
from start import start
from verify_examine import capture

try:
    start('fork-ready','baseline-fork','Overworld.15.7.0')
    state = call('sella-state','baseline-state')
    assert state['tick'] == 6950 and state['player'] == [34,7], state
    assert state['bench']['repaired'] and not any(item['BlueprintName']=='KnotflaxCord' for item in state['pack']), state
    keys('C', 'UpArrow')
    menu = call('world-actions','baseline-menu')
    row = next(row for row in menu['rows'] if row['Command']=='PrepareSoddenDressing')
    assert not row['IsDisabled'], menu
    keys('X')
    view = call('read-ui','baseline-overview')
    assert view['open'] and 'dressing bench' in view['title'], view
    assert 'sumpsieve pad alone' in ' '.join(section['Text'] for section in view['sections']), view
    capture('baseline-native-overview.png')
    print('Baseline',state['tick'], 'missing cord, enabled prepare row',view['count'],'pages',flush=True)
finally:
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda state: not state['playing'] and state['root'] is None, 50)
