from footing import *
from screen import choose_pack_item
label=sys.argv[1]
assert call('enable-slam-trace')
s=call('brace-combat-state',label+'-before')
prior=call('slam-trace',label+'-pretrace')
assert s['focus']['cd']==0 and s['hp']>=24 and not s['stun'] and not s['braced'],s
if label.startswith('braced'):
    choose_pack_item('31000','BraceBoots|',label+'-plant')
else:
    keys('Period')
for i in range(4):
    d=call('brace-combat-state',label+'-turn-'+str(i+1))
    trace=call('slam-trace',label+'-trace-'+str(i+1))
    new=[e for e in trace if e not in prior and (e['Kind']=='EquipmentBraceAbsorbed' or
        (e['ActorId']=='33194' and e['Kind']=='TacticUsed' and 'CommandSlam' in (e['PayloadJson'] or '')))]
    print(label,(d['x'],d['y']),d['tick'],d['hp'],d['braced'],d['stun'],new,flush=True)
    if any(e['Kind']=='TacticUsed' and e['TargetId']=='2699' for e in new):
        state=call('current',label+'-slam-log')
        assert any(' slams ' in line.lower() for line in state['log']),state
        if label.startswith('braced'):
            assert any(e['Kind']=='EquipmentBraceAbsorbed' and e['TargetId']=='31000' for e in new),new
            assert (d['x'],d['y'])==(s['x'],s['y']) and d['braced'] is None,d
        else: assert (d['x'],d['y'])!=(s['x'],s['y']),d
        call('brace-combat-state',label+'-outcome')
        try: snap(label+'-slam')
        except RuntimeError as e: print('Capture deferred',str(e)[:120])
        keep('ActualSlam'+label.title().replace('-',''))
        break
    if i==3 or d['hp']<22 or (label.startswith('braced') and not d['braced']):
        raise RuntimeError(('No qualifying Slam before stance ended',label,d,new))
    keys('Period')
