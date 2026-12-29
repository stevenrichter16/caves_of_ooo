from play_helpers import *
from caravan_helpers import approach,use,reply,back_out,keep
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap

contact=approach('tally-route')
print('contact',contact,flush=True)
keep('TallyRentalAdjacent')
use(contact,'Chat')
d=call('dialogue','tally-dialogue')
print('start',d,flush=True)
reply("Show me what's on the rack")
d=call('dialogue','tally-wares')
assert any("The loaner dagger." in choice for choice in d['choices']),d
print('wares',d,flush=True)
snap('tally-wares')
back_out()
print(call('stop','tally-stop'),flush=True)
await_ready(lambda s:not s['playing'] and s['root']==None,50)
print(call('final-environment','tally-final-editor'),flush=True)
