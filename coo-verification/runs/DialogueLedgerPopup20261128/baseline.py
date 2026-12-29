from caravan_helpers import approach, use, reply, back_out
from play_helpers import call, ROOT
from importlib.machinery import SourceFileLoader

snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
assert call('current')['tick']==5480
use(approach('tally-route'),'Chat')
d=call('dialogue','original-greeting')
assert d['open']
reply("Show me what's on the rack")
q=call('dialogue','original-rack')
assert len(q['choices'])>=4 and any('86 Ink' in c for c in q['choices'])
snap('01-original-rack')
back_out()
assert call('current')['tick']==5480
