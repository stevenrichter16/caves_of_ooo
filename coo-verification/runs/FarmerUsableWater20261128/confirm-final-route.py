from play_helpers import *
from importlib.machinery import SourceFileLoader
proof=SourceFileLoader('capture_water',str(ROOT/'capture-water.py')).load_module()
assert call('runtime-ready')['owned']
try:
    fixture=call('stage-supplies','final-fixture')
    keys('Period')
    first=call('inspect-settlement','final-first-wait')
    expected=json.loads((ROOT/'new-first-wait.json').read_text())['data']['result']
    assert first==expected,(first,expected)
    keys(*(['Period']*11))
    arrived=call('inspect-settlement','final-arrived')
    expected=json.loads((ROOT/'new-arrived.json').read_text())['data']['result']
    assert arrived==expected,(arrived,expected)
    keys('L','RightArrow','RightArrow','UpArrow')
    look=call('current','final-farmer-look')
    if look['mode']=='LookMode':
        proof.snap('05-dovrin-beside-cistern')
    keys('Escape')
    print('Final runtime matched first step and arrival',arrived,flush=True)
finally:
    call('stop','final-route-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
