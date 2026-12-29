from work import *
base=state('before-setup-walk')
assert (base['zone'],base['actor'])==('Overworld.17.7.0','2699') and obj(base,KIT)['standing']=='Loose',base
walk(41,3,'approach-the-loading-square')
m=work(41,4,'still-placement-offer')
choose(m,lambda r:r['Command'].startswith('SetDown|') and r['Command'].endswith('|'+KIT))
back_out()
done=state('actual-still-placement')
p=obj(done,KIT)
assert (p['x'],p['y'],p['standing'])==(41,4,'Installed'),done
m=aims(work(41,4,'cold-still-before-change'),KIT,'PlanFieldPickup|')
assert not any(r['Command'].startswith(('PlanFieldPickup|','AssignFieldGuard|')) for r in m['rows']),m
back_out()
print({k:done[k] for k in ('tick','x','y','hp')},p,flush=True)
