from work import *
from clay_prep_entry import pick_torch,count_clay
import subprocess
s=state('prep-recovery-start')
assert s['hp']>=15 and count_clay(s)==2 and obj(s,FLASK)['volume']==0
keep('ClayPreparedInDanger')
choose(aims(work(35,10,'prep-pack-kit'),KIT,by_prefix('TakeUp|')),by_prefix('TakeUp|'))
pick_torch()
s=state('prep-packed')
assert obj(s,KIT)['held']==s['actor'] and obj(s,TORCH)['held']==s['actor'] and obj(s,TORCH)['fuel']>16 and obj(s,FLASK)['volume']==0 and count_clay(s)==2,s
assert obj(s,'15135')['volume']==12 and obj(s,'15136')['volume']==12
print('Packed up with both target pools full',s['tick'],s['hp'],obj(s,TORCH)['fuel'],flush=True)
keep('PumpMaterials')
subprocess.run([sys.executable,'forge-pump.py'],check=True)
