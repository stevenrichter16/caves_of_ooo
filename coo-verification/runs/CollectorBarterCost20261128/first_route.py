from play_helpers import *
from caravan_helpers import keep
before=call('collector-state','sill-start')
assert before['seed']==64 and (before['zone'],before['x'],before['y'])==('Overworld.10.10.0',39,11),before
assert any(x['BlueprintName']=='DriedMeat' and x['n']==2 for x in before['pack']),before
keys('LeftShift+Comma')
assert call('collector-state','sill-atlas')['zone']=='WorldMap'
keys('Numpad7','UpArrow','LeftShift+Period')
entry=call('collector-state','field-first-visit')
print({k:entry[k] for k in ('zone','x','y','tick','hp','birds')},flush=True)
assert entry['zone']=='Overworld.9.8.0',entry
if not entry['birds']: sys.exit(13)
keep('CollectorArrival')
