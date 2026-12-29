from route_walk import *
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
label=sys.argv[1]
def field(name):
    s=call('rope-state',label+'-'+name)
    print({k:s[k] for k in ('zone','x','y','hp','tick','drams','cord')},flush=True)
    return s
start=field('start')
if start['zone']=='Overworld.3.6.0':
    keys('LeftShift+Comma','Numpad1','LeftShift+Period')
    surface=field('ginmere-surface')
    assert surface['zone']=='Overworld.2.7.0',surface
    down=next(x for x in surface['stairs'] if x['BlueprintName']=='StairsDown')
    walk_to({(down['x'],down['y'])},label+'-surface-stair')
    keys('LeftShift+Period')
before=field('first-level')
assert before['zone']=='Overworld.2.7.1' and sum(c['count'] for c in before['cord'])>=2,before
source=before['anchors'][0]
s=walk_to({(source['X']-dx,source['Y']-dy) for dx,dy in moves},label+'-upper-adjacent')
if label=='old':
    keep('ReadyWithCord')
r,menu=read_anchor(s,label+'-ready-reader')
assert any(row['Command']=='RigRopeShortcut' and not row['IsDisabled'] for row in menu['rows']),menu
if label=='new':
    assert any('Rig the rope from here with two knotflax cord' in s['Text'] for s in r['sections']),r
keys('C',moves[(source['X']-s['x'],source['Y']-s['y'])])
v=call('world-actions',(label+'-rig-menu'))
if any(row['Command']=='PickTarget:'+source['ID'] for row in v['rows']):
    choose(v,'PickTarget:'+source['ID'])
    v=call('world-actions',label+'-rig-target')
snap(label+'-ready')
choose(v,'RigRopeShortcut')
after=field('rigged')
assert after['anchors'][0]['Installed'] and after['tick']==s['tick']+10 and sum(c['count'] for c in after['cord'])==sum(c['count'] for c in s['cord'])-2,(s,after)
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
