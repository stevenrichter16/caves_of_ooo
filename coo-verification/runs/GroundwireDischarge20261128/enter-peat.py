from play_helpers import *
s=call('current')
assert s['zone']=='WorldMap' and (s['x'],s['y'])==(40,13),s
keys(*(['Numpad9']*3+['RightArrow']*4))
atlas=call('current','peat-atlas')
assert atlas['zone']=='WorldMap' and (atlas['x'],atlas['y'])==(47,10),atlas
print(atlas['contents'],flush=True)
keys('LeftShift+Period')
s=call('current','peat-arrival')
assert s['zone']=='Overworld.17.7.0',s
print('Peat Works',tuple(s[k] for k in ('x','y','tick','hp')),flush=True)
