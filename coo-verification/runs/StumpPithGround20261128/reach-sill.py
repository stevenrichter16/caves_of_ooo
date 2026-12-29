from walk import walk
from play_helpers import *
walk(34,8,'stump-exit')
keys('LeftShift+Comma')
atlas=call('current','atlas-from-stump')
print({k:atlas[k] for k in ('zone','x','y','tick','hp')},flush=True)
assert atlas['zone']=='WorldMap' and (atlas['x'],atlas['y'])==(34,8),atlas
keys(*(['RightArrow']*6+['DownArrow']*5))
sill=call('current','atlas-at-sill')
assert sill['zone']=='WorldMap' and (sill['x'],sill['y'])==(40,13),sill
keys('LeftShift+Period')
current=call('current','arrived-sill')
print({k:current[k] for k in ('zone','x','y','tick','hp')},flush=True)
