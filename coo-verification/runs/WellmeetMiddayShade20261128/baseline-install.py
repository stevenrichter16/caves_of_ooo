from play_helpers import *
import importlib
media=importlib.import_module('caravan-media')

try:
    kit=call('kit-and-placement','isolated-awning-fixture')
    assert kit['valid'] and kit['playerPin']=='traveller:65:Overworld.19.14.0',kit
    keys('Numpad3')
    player=call('current','placement-approach')
    assert (player['x'],player['y'])==(41,15),player
    keys('I')
    state=call('inventory-state')
    if state['panel']==0: keys('Tab')
    keys('Slash','A','W','N','I','N','G','Enter','Enter')
    state=call('inventory-state','awning-inventory-commands')
    index=next(i for i,r in enumerate(state['actions']) if '|41|15|42|16|' in r and 'SetDown|' in r)
    keys(chr(ord('A')+index))
    for _ in range(3):
        if call('current')['mode']=='Normal': break
        keys('Escape')
    placed=call('actors-and-cover','baseline-installed-awning')
    actor=next(a for a in placed['creatures'] if a['id']==kit['playerPin'])
    standing=next(a for a in placed['shade'] if a['id']==kit['kit'])
    assert standing['standing'] and (standing['x'],standing['y'])==(42,16),standing
    assert (actor['x'],actor['y'])==(44,16) and not actor['cover'],actor
    media.snap('01-previous-traveller-outside-shade')
    print('Baseline installs the one awning',placed['tick'],actor['x'],actor['y'],standing,flush=True)
finally:
    call('stop','baseline-awning-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
