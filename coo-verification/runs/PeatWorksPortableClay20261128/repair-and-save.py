from play_helpers import *
from caravan_helpers import choose,keep
from caravan_media import snap
def pick(command):
    for _ in range(2):
        m=call('world-actions')
        idx=next(i for i,row in enumerate(m['rows']) if row['Command']==command and not row['IsDisabled'])
        now=next(i for i,row in enumerate(m['rows']) if row['Display']==m['selected'])
        if idx==now: keys('Enter'); return
        keys(*(['DownArrow' if idx>now else 'UpArrow']*abs(idx-now)))
    m=call('world-actions')
    assert m['selected']==next(r['Display'] for r in m['rows'] if r['Command']==command),m
    keys('Enter')
state=call('portable-clay-state')
assert state['tick']==3210 and sum(o['units'] for o in state['objects'] if o['BlueprintName']=='FireClay')==2,state
keys('RightArrow','RightArrow','C','N')
m=call('world-actions','rig-two-clay-menu')
assert any(r['Command']=='RepairObject' for r in m['rows']),m
snap('03-rig-repair-bill')
before=call('portable-clay-state','before-rig-repair')
pick('RepairObject')
fixed=call('portable-clay-state','after-rig-repair')
assert fixed['tick']==before['tick']+10 and fixed['hp']==41
assert not any(o['BlueprintName']=='FireClay' for o in fixed['objects']),fixed
assert next(o for o in fixed['objects'] if o['ID']=='13167')['repaired'],fixed
keys('C','N')
ready=call('world-actions','rig-restored-forge-menu')
assert any(r['Command']=='CraftKit' and not r['IsDisabled'] for r in ready['rows']),ready
snap('04-restored-field-rig')
keys('Escape')
keep('Repaired3240')
print('Archived repaired rig after ordinary work at',fixed['tick'], flush=True)
