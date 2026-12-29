from route_walk import *
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
before=call('rope-state','upper-retained-start')
assert before['zone']=='Overworld.2.7.1' and before['anchors'] and not before['anchors'][0]['Installed'] and not before['cord'],before
assert 'Overworld.2.7.2' not in before['cached'],before
anchor=before['anchors'][0]
goals={(anchor['X']-dx,anchor['Y']-dy) for dx,dy in moves}
s=walk_to(goals,'upper-before-lower-visit')
print({k:s[k] for k in ('zone','x','y','hp','tick','anchors')},flush=True)
r,v=read_anchor(s,'upper-unvisited-reader')
print(r['title'],r['lines'],v['rows'],flush=True)
assert any('will rig' in section['Text'] for section in r['sections']) and not any(row['Command']=='RigRopeShortcut' for row in v['rows']),r
keep('UpperUnvisited')
