from book_buyer import *
from restart_buyer import fork_archive
from collections import Counter
fork_archive('Booked','open-fresh')
baseline=state('open-booked-fresh-continue');assert baseline['tick']==1070 and baseline['phase']=='Collecting' and baseline['Escrow']==16 and baseline['Payout']==0,baseline
print(call('open-crossing','exact-crossing-opened'),flush=True)
contacts=[]; seen_phase=set()
for i in range(54):
    s=call('buyer-state',f'open-walk-{i:02d}')
    pos=(s['bx'],s['by']);phase=s['phase']
    if pos==(28,17): contacts.append((s['tick'],phase,s['holder'],s['Payout']))
    if phase not in seen_phase: print('open-phase',s['tick'],pos,phase,s['Payout'],s['Note'],flush=True); seen_phase.add(phase)
    if phase in ('Delivered','Failed'): break
    assert s['hp']>14 and s['buyerHP']>0,s
    near=pos[0] is not None and abs(pos[0]-28)+abs(pos[1]-17)<=7
    keys(*(['Period']*(1 if near else 5)))
else:raise RuntimeError(('actual open route did not finish',contacts,s))
(ROOT/'open-branch-summary.json').write_text(json.dumps({'contacts':contacts,'terminal':s},indent=2)+'\n')
print('open-crossing actual contacts',contacts,flush=True)
