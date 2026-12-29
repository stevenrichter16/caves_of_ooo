from caravan_helpers import approach, use, reply, back_out
from play_helpers import call, ROOT
from importlib.machinery import SourceFileLoader

snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
original=call('tally-ledger','tally-before')
if not call('dialogue')['open']:
    use(approach('tally-route'),'Chat')
    reply("Show me what's on the rack")
d=call('dialogue','actual-rack')
assert d['open'] and d['node']=='Wares' and any('86 Ink' in text for text in d['choices'])
for _ in range(8):
    g=call('viewport-observe','actual-viewport')
    if not g['revealing']: break
assert not g['revealing']
assert g['tick']==5480 and g['node']=='Wares'
assert max(abs(value) for value in g['centerOffset'].values()) <= 1, g
m=g['map']; c=g['card']
for axis,extent in (('x','width'),('y','height')):
    assert m[axis] < c[axis] and c[axis]+c[extent]<m[axis]+m[extent],g
snap('centered-rack')
back_out()
assert call('tally-ledger','tally-after')==original
print(g,flush=True)
