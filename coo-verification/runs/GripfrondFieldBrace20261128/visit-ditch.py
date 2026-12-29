from caravan_helpers import *
s=call('grip-state','wrap-before-atlas')
assert (s['x'],s['y'],s['tick'],s['hp'])==(67,17,7710,42) and s['brace'] is None,s
keys('LeftShift+Comma')
w=call('current','stump-atlas-brace-route')
assert w['zone']=='WorldMap' and (w['x'],w['y'])==(34,7),w
keys(*(['Numpad3']+['DownArrow']*5))
w=call('current','ditch-atlas')
assert w['zone']=='WorldMap' and (w['x'],w['y'])==(35,13),w
keys('LeftShift+Period')
d=call('ditch-observe','ditch-native-arrival')
assert d['zone']=='Overworld.5.10.0' and any(r['bp']=='SpreadDitchMate' and r['worn'] for r in d['rivals']),d
print(d,flush=True)
keep('DitchArrival')
