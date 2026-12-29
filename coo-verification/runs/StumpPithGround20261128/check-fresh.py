from footing import read_ground
from play_helpers import *
after=json.loads((ROOT/'after-footing.json').read_text())['data']['result']
fresh=call('stump-state','fresh-crossed')
assert fresh==after,(fresh,after)
assert call('current','fresh-crossed-runtime')['mode']=='Normal'
print('Fresh Continue matched',len(after),'top-level fields including exact pickups, tile and physical pools',flush=True)
