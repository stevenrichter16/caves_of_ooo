from route_walk import *
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
label='new'
def field(name):
    s=call('rope-state',label+'-'+name)
    print({k:s[k] for k in ('zone','x','y','hp','tick','drams','cord')},flush=True)
    return s
after=s=field('rigged-resume')
source=s['anchors'][0]
assert source['Installed'] and s['tick']==3320 and s['cord']==[{'ID':'22711','count':1}],s
r,v=read_anchor(after,label+'-upper-installed',(lambda: snap('03-descend')) if label=='new' else None)
if label=='new':
    assert any('descend' in s['Text'].lower() for s in r['sections']) and 'will rig a reciprocal rope' not in str(r),r
assert not any(row['Command']=='RigRopeShortcut' for row in v['rows']),v
keys(moves[(source['X']-s['x'],source['Y']-s['y'])], 'LeftShift+Period')
below=field('rope-descended')
assert (below['zone'],below['x'],below['y'])==('Overworld.2.7.2',23,18),below
keys('UpArrow')
bs=field('lower-step-out')
r,v=read_anchor(bs,label+'-lower-installed',(lambda: snap('04-climb')) if label=='new' else None)
if label=='new':
    assert any('climb' in s['Text'].lower() for s in r['sections']) and 'will rig a reciprocal rope' not in str(r),r
keys('DownArrow','LeftShift+Comma')
above=field('rope-climbed')
assert (above['zone'],above['x'],above['y'])==('Overworld.2.7.1',23,18),above
keep(label.capitalize()+'RopeRoundTrip')
