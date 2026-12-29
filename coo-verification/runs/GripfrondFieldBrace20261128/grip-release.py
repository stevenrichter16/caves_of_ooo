from caravan_helpers import *
s=call('grip-state','blocked-west-brace')
note=call('current','blocked-west-log')
assert s['brace'] and s['brace']['current'] and (s['x'],s['y'])==(66,17) and note['mode']=='Normal',s
g=call('grid')
step=next((delta for delta in [(1,0),(0,-1),(1,-1),(-1,-1)]
           if g['rows'][s['y']+delta[1]][s['x']+delta[0]]=='.'),None)
assert step, (s,g['rows'][16:19])
keys(moves[step])
after=call('grip-state','successful-move-released-brace')
assert (after['x'],after['y'])==(s['x']+step[0],s['y']+step[1]) and after['brace'] is None,after
keep('WrapReadyForEncounter')
print('Blocked west kept stance; actual move released it.',after['x'],after['y'],after['tick'],after['hp'],after['wraps'],flush=True)
