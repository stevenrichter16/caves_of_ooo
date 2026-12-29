from route_walk import *
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
mode=sys.argv[1]
start=call('rope-state',mode+'-before-reading')
assert not start['cord'],start
r,v=read_anchor(start,mode+'-examined')
text='\n'.join(s['Text'] for s in r['sections'])
assert 'will rig a reciprocal rope' not in text and 'knotflax cord' in text,text
expected={'unvisited':'ordinary stairs','short':'need two usable'}
assert expected[mode] in text,text
rope=next(row for row in v['rows'] if row['IsDisabled'] and 'rig rope' in row['Display'])
assert expected[mode] in rope['DisabledReason'],rope
anchor=start['anchors'][0]
keys('C',moves[(anchor['X']-start['x'],anchor['Y']-start['y'])])
view=call('world-actions',mode+'-popup')
if any(row['Command']=='PickTarget:'+anchor['ID'] for row in view['rows']):
    choose(view,'PickTarget:'+anchor['ID'])
    view=call('world-actions',mode+'-popup-anchor')
target=next(i for i,row in enumerate(view['rows']) if row['Command']==rope['Command'])
selected=next(i for i,row in enumerate(view['rows']) if row['Display']==view['selected'])
delta=target-selected
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
if mode=='short': snap('01-short-of-cord')
keys('Enter')
back_out()
end=call('rope-state',mode+'-after-refusal')
for k in ('zone','x','y','tick','hp','drams','cached','cord','stairs','anchors'):
    assert end[k]==start[k],(k,start[k],end[k])
print(mode,'read and refusal',start['tick'],rope['DisabledReason'],flush=True)
