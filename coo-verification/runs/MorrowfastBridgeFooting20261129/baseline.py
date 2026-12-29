import json
from pathlib import Path
from helpers import ROOT, call, enter_game, keys, stop

try:
    src = json.loads((ROOT.with_name('RouteJournal20261129') / 'archives/NamedWestBankRoute/receipt.json').read_text())
    enter_game(Path(src['archive']), src['files'], 'Overworld.3.6.0', 'baseline')
    before = call('bridge-state','baseline-before')
    assert (before['X'],before['Y'])==(21,14) and not before['wet'], before
    keys('RightArrow','RightArrow')
    on = call('bridge-state','baseline-on-deck')
    assert (on['X'],on['Y'])==(23,14) and on['wet'] and on['coat'] and not on['route'], on
    print('Ordinary baseline crossed onto the deck and got wet.', flush=True)
finally:
    stop('baseline-cleanup')
