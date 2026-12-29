from play_helpers import *
from caravan_helpers import choose
from caravan_media import snap
placement=call('world-actions')
choose(placement,'SetDown|Overworld.17.7.0|53|4|54|5|15138')
placed=call('portable-clay-state','placed-still')
assert (placed['x'],placed['y'],placed['tick'],placed['hp'])==(53,4,3140,41),placed
assert any(o['ID']=='15138' and (o['x'],o['y'])==(54,5) for o in placed['objects'])
keys('C','N')
cold=call('world-actions','still-cold-menu')
bake=next(row for row in cold['rows'] if row['Display'].startswith('bake'))
assert bake['IsDisabled'] and bake['DisabledCode']=='no_fire',bake
print(bake,flush=True)
snap('01-still-needs-fire')
keys('Escape','I','Tab','U')
