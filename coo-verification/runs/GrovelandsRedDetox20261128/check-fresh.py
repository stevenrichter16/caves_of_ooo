import json
from play_helpers import ROOT, call

prior = json.loads((ROOT / 'clean-brew-paid.json').read_text())['data']['result']
fresh = call('detox-state', 'fresh-cleansed-tonic')
for key in ('zone','x','y','tick','hp','nearStill','items'):
    assert fresh[key] == prior[key], (key, fresh.get(key), prior.get(key))
assert any(item['bp'] == 'BrewedTonic' and item['healing'] == '2d4' for item in fresh['items'])
print('Fresh Continue matched exact inventory, wound state, turn and position.', flush=True)
