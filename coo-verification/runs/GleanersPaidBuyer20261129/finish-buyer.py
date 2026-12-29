from book_buyer import *
from walk import walk

def wait_for_phase(phase,label):
    settled=0;last=None
    for i in range(15):
        s=state(f'{label}-{i:02d}')
        if s['phase']==phase: return s
        if s['phase']=='Failed' or s['buyerHP']<=0 or s['hp']<=14: raise RuntimeError((label,s))
        p=(s['bx'],s['by'])
        settled=settled+1 if last==p else 0; last=p
        if settled==3: raise RuntimeError((label,'native buyer is paused',s))
        keys(*(['Period']*(3 if (phase=='Carrying' and abs(p[0]-s['postX'])+abs(p[1]-s['postY'])<8) else 6)))
    raise RuntimeError((label,'route remained unfinished'))

booked=call('buyer-state'); assert booked['phase']=='Collecting',booked
pre=booked['drams']
shipping=wait_for_phase('Carrying','intact-outbound')
assert shipping['Payout']==16 and shipping['Escrow']==0 and shipping['holder']==shipping['buyer'] and shipping['drams']==pre,shipping
m=marker('RightArrow',shipping['post'],'take-payment-menu')
cmd=next(r['Command'] for r in m['rows'] if r['Command'].startswith('GleanersClayPayout:') and not r['IsDisabled'])
capture('02-payment-at-pickup');choose(m,cmd);back_out()
paid=state('intact-paid');assert paid['drams']==pre+16 and paid['Payout']==0 and paid['holder']==paid['buyer'],paid
archive('PaidWhileCarrying')
received=wait_for_phase('Delivered','intact-return')
assert (received['bx'],received['by'])==(received['HomeX'],received['HomeY']),received
walk(40,7,'walk-back-to-well')
s=state('beside-steward-and-well'); assert (s['x'],s['y'])==(40,7) and s['phase']=='Delivered',s
m=marker('DownArrow',s['buyer'],'release-two-menu');print(m,flush=True)
cmd=next(r['Command'] for r in m['rows'] if r['Command'].startswith('GleanersClayRelease:') and not r['IsDisabled'])
capture('03-steward-back-at-well');choose(m,cmd);back_out()
handed=state('exact-two-clay-released');ids={i['ID'] for i in handed['inventory']};assert handed['phase']=='Released' and {handed['stock'],handed['cargo']}<=ids,handed
keys('C','N');m=call('world-actions','repair-well-menu')
if not any(r['Command']=='RepairObject' and not r['IsDisabled'] for r in m['rows']):
    if any(r['Command']=='PickCell' for r in m['rows']): choose(m,'PickCell');m=call('world-actions')
    if any(r['Command']==f"PickTarget:{handed['well']}" for r in m['rows']): choose(m,f"PickTarget:{handed['well']}");m=call('world-actions','repair-well-menu')
choose(m,'RepairObject');back_out()
repaired=state('ordinary-repaired-well'); ids={i['ID'] for i in repaired['inventory']}
assert repaired['wellReady'] and {repaired['stock'],repaired['cargo']}.isdisjoint(ids) and repaired['drams']==pre+16,repaired
archive('RepairedWell')
keys('C','N');m=call('world-actions','restored-well-opens-water');print(m,flush=True);capture('04-water-at-the-restored-well');back_out()
