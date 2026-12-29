from walk import walk
from footing import *
walk(23,6,'ditch-hedge-approach')
s=call('grip-state','at-hedge-with-wrap')
assert any(i['id']=='31019' and i['worn'] for i in s['wraps']),s
m=select_ground('LeftArrow','ditch-hedge-wrap-actions')
assert all(not a['Command'].startswith('BraceGrip|') for a in m['rows']),m
r=call('ditch-observe','ditch-at-hedge')
print(r,flush=True)
try: snap('wrap-at-hedge')
except RuntimeError as e: print('Capture deferred',str(e)[:120],flush=True)
back_out()
keep('AtHedge')
