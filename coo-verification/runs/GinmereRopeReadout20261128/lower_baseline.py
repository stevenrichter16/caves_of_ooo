from route_walk import *
start=call('rope-state')
assert start['zone']=='Overworld.2.7.1' and not start['cord'],start
s=walk_to({(40,12)},'ordinary-downstairs')
keys('LeftShift+Period')
lower=call('rope-state','lower-first-visit')
assert lower['zone']=='Overworld.2.7.2' and len(lower['anchors'])==1 and not lower['cord'] and lower['hp']>0,lower
anchor=lower['anchors'][0]
s=walk_to({(anchor['X']-dx,anchor['Y']-dy) for dx,dy in moves},'lower-default-approach')
r,v=read_anchor(s,'lower-no-cord-reader')
print(r['title'],r['lines'],v['rows'],flush=True)
assert any('lower terrace' in section['Text'] for section in r['sections']),r
assert any(row['Command']=='RigRopeShortcut' and not row['IsDisabled'] for row in v['rows']),v
keep('LowerBothEndsNoCord')
