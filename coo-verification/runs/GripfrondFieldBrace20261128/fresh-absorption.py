from play_helpers import *
old=json.loads((ROOT/'braced-delayed-outcome.json').read_text())['data']['result']
fresh=call('brace-combat-state','fresh-after-absorption')
for key in ('zone','x','y','tick','hp','speed','braced','stun','focus','worn'):
    assert old[key]==fresh[key],(key,old[key],fresh[key])
assert (fresh['x'],fresh['y'])==(13,11) and fresh['braced'] is None
print('Fresh Continue retained held position, equipment, consumed stance and saved status.',flush=True)
