from play_helpers import *
def show(name):
    state=call('current',name)
    print({k:state[k] for k in ('zone','x','y','tick','hp','mode')},flush=True)
    return state
start=show('depth3-before-ascent')
assert (start['zone'],start['x'],start['y'])==('Overworld.12.3.3',39,13)
keys('LeftShift+Comma')
mid=show('depth2-from-below')
assert mid['zone']=='Overworld.12.3.2',mid
grid=call('grid','depth2-grid')
for i in range(9,16): print(i,grid['rows'][i][34:46],flush=True)
if (mid['x'],mid['y'])==(39,13):
    keys('Numpad9')
up=show('depth2-upstairs')
assert (up['x'],up['y'])==(40,12),up
keys('LeftShift+Comma')
d1=show('depth1-from-below')
assert (d1['zone'],d1['x'],d1['y'])==('Overworld.12.3.1',40,12),d1
