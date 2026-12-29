from book_buyer import *
from restart_buyer import fork_archive
s=state('fresh-continued-repair')
prior=json.loads((ROOT/'ordinary-repaired-well.json').read_text())['data']['result']
fields=('tick','hp','drams','buyer','phase','Budget','Escrow','Payout','seller','box','holder','contained','cargo','stock','OrderID','bx','by','well','wellReady','inventory','publicPhase')
assert {k:s.get(k) for k in fields}=={k:prior.get(k) for k in fields},s
keys('C','N'); m=call('world-actions','fresh-well-actions'); print(m,flush=True)
if not any('DrawWell' in r['Command'] or r['Display'].startswith('draw water') for r in m['rows']):
    if any(r['Command']=='PickCell' for r in m['rows']): choose(m,'PickCell'); m=call('world-actions')
    cmd=f"PickTarget:{s['well']}"
    if any(r['Command']==cmd for r in m['rows']): choose(m,cmd); m=call('world-actions','fresh-well-actions')
water=next(r for r in m['rows'] if r['Display'].startswith('draw water') and not r['IsDisabled']);choose(m,water['Command']);back_out()
end=state('actual-water-after-continue');print(end['recent'],flush=True)
