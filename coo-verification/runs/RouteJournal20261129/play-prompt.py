import json
from pathlib import Path
import time

from play import ROOT, enter_game, call, route, keys, choose, snap, stop, archive

def click(button):
    source = (ROOT / 'prompt-click-template.cs').read_text().replace('BUTTON', json.dumps(button))
    (ROOT / 'prompt-click.cs').write_text(source)
    receipt = call('prompt-click', f'prompt-click-{button.lower()}')
    assert '[Enter] Save' in receipt['footer'] or '[A] Save' in receipt['footer'], receipt
    time.sleep(.55)

try:
    source = json.loads((ROOT / 'archives/DraftAtCrossing/receipt.json').read_text())
    enter_game(Path(source['archive']), source['files'], 'Overworld.3.6.0', 'prompt')
    before = route('prompt-start')
    keys('F4')
    choose('Finish and name this route')
    keys('F', 'O', 'R', 'D')
    snap('02-name-and-save-a-route')
    click('Cancel')
    cancelled = route('prompt-cancelled')
    assert cancelled['mode']=='Normal' and cancelled['draft']==before['draft'] and not cancelled['saved'], cancelled
    keys('F4')
    choose('Finish and name this route')
    keys('F', 'O', 'R', 'D')
    click('Save')
    after = route('prompt-saved')
    assert after['mode']=='Normal' and not after['draft'],after
    assert after['tick']==before['tick'] and after['saved'][0]['Name']=='ford',after
    assert after['saved'][0]['points']==before['draft']['points'],after
    print('Native Save and Cancel buttons passed without spending time', flush=True)
finally:
    stop('prompt-cleanup')
    after = call('final-environment', 'environment-after')
    assert after['saveRoot'] is None and not after['playing'] and not after['sceneDirty'], after
