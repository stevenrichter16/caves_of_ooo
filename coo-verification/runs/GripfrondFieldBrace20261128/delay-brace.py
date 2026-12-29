from caravan_helpers import *
assert call('enable-slam-trace')
base=call('brace-combat-state','delay-branch-before')
keys('Period')
d=call('brace-combat-state','delay-before-plant')
assert (d['x'],d['y'])==(base['x'],base['y']) and d['focus'] and d['focus']['cd']==0 and not d['stun'] and d['hp']>=24,d
keep('SlamReadyDelayed')
