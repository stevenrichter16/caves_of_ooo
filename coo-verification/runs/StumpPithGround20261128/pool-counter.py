from footing import *
from pathlib import Path
before=call('stump-state','live-stocked-pool-before')
assert (before['x'],before['y'])==(30,19),before
def compare(s):
    c=next(c for c in s['nearby'] if (c['x'],c['y'])==(30,20))
    return next(a['volume'] for a in c['objects'] if a['id']=='7141'),next((a['Turns'] for a in c['coatings'] or [] if a['Id']=='oil'),0)
assert compare(before)==(120,0),before
view=find_group(select_ground('DownArrow','stocked-pool-actions-before'),'spread-on-stocked-pool')
choose(view,material(view,'Film'))
after=call('stump-state','live-stocked-pool-with-oil')
assert compare(after)==(120,7),after
reader=read_ground('DownArrow','stocked-pool-oil-reader')
assert 'slip chance' in str(reader['sections']).lower() and 'wick this thin' not in str(reader['sections']).lower(),reader
view=find_group(select_ground('DownArrow','stocked-pool-actions-oiled'),'stocked-pool-tool-actions')
assert all('|Wick|' not in a['Command'] for a in view['rows']),view
back_out()
state=call('stump-state','live-stocked-pool-after-inspection')
assert state==after,(state,after)
print('Live stocked pool kept 120 water alongside its separate oil film. No wick row or clue offered.',flush=True)
