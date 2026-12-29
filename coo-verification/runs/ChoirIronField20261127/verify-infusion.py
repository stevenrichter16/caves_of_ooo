from routes import *
a=current('infused-final',x=56,y=6,tick=7520)
s=call('enhancement-state','infusion-outcome')
assert len(s['ore'])==1 and s['ore'][0]['n']==1 and s['bonus']==6 and s['weapon']=='2703' and s['modifications']==1,s
print(s,flush=True)
call('capture-done')
keys('F5')
archive('InfusedDag','start-forge-receipt')
