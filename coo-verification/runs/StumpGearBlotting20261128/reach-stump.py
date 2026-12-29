from play import travel_map
from play_helpers import *
travel_map(34,8,'travel-to-stump')
s=call('stump-options','stump-arrival')
assert s['zone']=='Overworld.4.5.0' and not s['pith'],s
print(s,flush=True)
