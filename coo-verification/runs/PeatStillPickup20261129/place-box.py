from work import *
from start import start
import subprocess
try:
    box=call('supply-box','one-supplied-box')
    command=f"SetDown|Overworld.17.7.0|41|3|40|3|{box['ID']}"
    choose(work(40,3,'box-placement-offer'),command)
    back_out()
    m=aims(work(41,4,'baseline-unbound-still'),KIT,by_prefix('PlanFieldPickup|'))
    assert m['target']==KIT and not any(r['Command'].startswith(('PlanFieldPickup|','AssignFieldGuard|')) for r in m['rows']),m
    back_out()
    done=state('old-placed-still-and-box')
    assert done['tick']==5030 and obj(done,KIT)['standing']=='Installed',done
    keys('F5')
    subprocess.run([sys.executable,'archive.py','BothPlaced','initial-start.json','c6079358f8fc4e4d83fd8416612932e3'],check=True,stdout=subprocess.DEVNULL)
    print('The same still and exact box are installed. Old runtime has no plan.',done['tick'],box,flush=True)
finally:
    if call('runtime-ready')['owned']:
        call('stop')
        await_ready(lambda x:not x['playing'] and x['root'] is None,55)
