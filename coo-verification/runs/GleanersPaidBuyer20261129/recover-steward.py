from book_buyer import *
from restart_buyer import fork_archive
for i in range(30):
    e=call('compiled')
    if e['loaded'] and not e['compiling'] and not e['playing']: break
    time.sleep(.4)
else:raise RuntimeError('Runtime not ready')
fork_archive('StewardDrivenOut','displacement-fresh')
s=state('displacement-fresh-continue');assert s['tick']==1990 and s['phase']=='Delivered' and s['drams']==59 and s['holder']==s['buyer'] and s['target']=='2075',s
print(call('clear-displacing-hostile','exact-hostile-departure'),flush=True)
for i in range(7):
    s=state(f'steward-recovery-{i:02d}')
    if (s['bx'],s['by'])==(s['HomeX'],s['HomeY']): break
    keys(*(['Period']*4))
else:raise RuntimeError(('steward did not return to the well',s))
assert s['phase']=='Delivered' and s['holder']==s['buyer'] and s['drams']==59 and s['Payout']==0,s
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
assert repaired['wellReady'] and {repaired['stock'],repaired['cargo']}.isdisjoint(ids) and repaired['drams']==59,repaired
archive('RepairedWell')
keys('C','N');m=call('world-actions','restored-well-opens-water');print(m,flush=True);capture('04-water-at-the-restored-well');back_out()
