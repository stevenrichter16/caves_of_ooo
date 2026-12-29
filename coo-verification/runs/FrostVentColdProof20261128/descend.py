from frost_actions import *
from caravan_helpers import keep
s=state('before-return-to-vents')
assert (s['zone'],s['x'],s['y'])==('Overworld.12.3.1',19,10)
keys(*(['Numpad3']*3+['RightArrow']*12+['Numpad9']+['RightArrow']*5))
d=state('d1-downstairs')
assert (d['x'],d['y'])==(40,12),d
keys('LeftShift+Period','Numpad1','LeftShift+Period')
d=state('d3-on-return')
assert (d['zone'],d['x'],d['y'])==('Overworld.12.3.3',39,13) and d['hp']>0,d
g=call('grid','d3-return-grid')
print('\n'.join(str(y)+' '+g['rows'][y][38:67] for y in range(8,18)),flush=True)
keys(*(['RightArrow']*12))
d=state('d3-approaching-frost')
assert (d['x'],d['y'])==(51,13) and d['hp']>0,d
g=call('grid','d3-approach-grid')
print('\n'.join(str(y)+' '+g['rows'][y][38:67] for y in range(8,18)),flush=True)
keep('FrostApproach')
