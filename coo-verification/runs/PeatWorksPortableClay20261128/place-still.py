from play_helpers import *
from caravan_helpers import choose
from caravan_media import snap
m=call('world-actions')
assert m['mode']=='WorldActionMenuOpen',m
choose(m,'FillLiquidVessel|15135|bog-mire')
drawn=call('portable-clay-state','shed-mire-drawn')
flask=next(e for e in drawn['objects'] if e['ID']=='9873')
assert flask['volume']==12 and flask['liquid']=='bog-mire',drawn
assert all(e['ID']!='15135' or e['volume']==0 for e in drawn['objects']),drawn
assert next(e['volume'] for e in drawn['objects'] if e['ID']=='15136')==12,drawn
assert (drawn['x'],drawn['y'],drawn['tick'],drawn['hp'])==(53,4,3130,41),drawn
keys('C','N')
ground=call('world-actions','placement-menu')
print({k:[(x['Display'],x['Command'],x['DisabledCode']) for x in ground['rows']] for k in ('placement',)},flush=True)
