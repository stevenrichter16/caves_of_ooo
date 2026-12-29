import json
from pathlib import Path
from helpers import enter_game, stop
from play_helpers import ROOT, await_ready, call
seed=json.loads((ROOT/'source-pin.json').read_text())
try:
    await_ready(lambda s: not s["playing"] and not s["compiling"] and s["root"] is None)
    enter_game(Path(seed['archive']),seed['files'],'Overworld.11.10.0','probe')
    print(json.dumps(call('pace-state','probe-1020'),separators=(',',':')),flush=True)
finally:
    stop('probe-cleanup')
