from play_helpers import *
from caravan_helpers import back_out
torch_id='5af19e50c1904d1bae18f0978a67e61a'
v=call('tool-torch','tools-before-torch')
assert v['panel']==6,v
target=next(r['index'] for r in v['rows'] if r['id']==torch_id)
delta=target-v['cursor']
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
keys('Enter')
popup=call('tool-torch','exact-torch-popup')
assert popup['owner']==torch_id,popup
drop=next(row['i'] for row in popup['actions'] if row['command']=='drop')
delta=drop-popup['popupIndex']
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
keys('Enter')
back_out()
placed=call('portable-clay-state','torch-on-dry-floor')
torch=next(e for e in placed['objects'] if e['ID']==torch_id)
assert (torch['x'],torch['y'],torch['held'],torch['flame'])==(53,4,None,True),torch
assert torch['fuel']>=22,torch
keys('C','N')
menu=call('world-actions','heated-still-menu')
print([row for row in menu['rows'] if row['Display'].startswith(('bake','settle'))],flush=True)
