from footing import *
def ground_value(state,x=61,y=9):
    return next(tile['charge'] for tile in state['tiles'] if (tile['X'],tile['Y'])==(x,y))
s=call('groundwire-state','new-ground-action-before')
assert (s['x'],s['y'])==(61,8) and s['charge']>0 and not s['blocked'],s
assert ground_value(s)==0,s
view=select_ground('DownArrow','new-ground-choices')
row=next(a for a in view['rows'] if a['Command'].startswith('GroundCharge|'))
print(row,flush=True)
assert row['Hint']=='Clears held charge in 1 turn. Sends up to 2 here. Wet or metal can carry it.',row
index=view['rows'].index(row)
cursor=next(i for i,r in enumerate(view['rows']) if r['Display']==view['selected'])
delta=index-cursor
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
view=call('world-actions','new-highlighted-grounding')
assert view['selected']==row['Display'],view
try:
    snap('01-grounding-quote')
except RuntimeError as e:
    print('Capture',str(e)[:120],flush=True)
choose(view,row['Command'])
after=call('groundwire-state','new-ground-result')
print({k:after[k] for k in ('charge','duration','hp','tick','resistance')},'target',ground_value(after),flush=True)
assert (after['x'],after['y'])==(61,8) and after['tick']>s['tick'] and ground_value(after)>0,after
assert after['charge'] is None and after['equipped']==s['equipped'],after
keep('NewGrounded')
read_ground('DownArrow','new-tile-readout','02-charged-stone')
