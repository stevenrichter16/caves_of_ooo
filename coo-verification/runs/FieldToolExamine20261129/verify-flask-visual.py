from verify_examine import *

try:
    start('fork-archive', 'fork-receipt', 'Overworld.19.7.0')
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
    keys('F1')
    flask = call('read-ui', 'flask-visual')
    assert 'Draw water into flask' in ' '.join(flask['lines']), flask
    assert 'Empty. Holds 12 units' in ' '.join(flask['lines']), flask
    capture('03-empty-flask-examine.png')
    print('Empty-flask full read on page', flask['page'] + 1, 'of', flask['count'], flush=True)
finally:
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda state: not state['playing'] and state['root'] is None, 50)
