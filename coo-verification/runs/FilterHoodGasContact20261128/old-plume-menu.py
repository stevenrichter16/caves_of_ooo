from footing import *
selection=select_ground('RightArrow','old-cloud-options')
p=call('gas-menu','old-cloud-status')
print('Old plume menu',p,flush=True)
try: snap('old-mire-menu')
except RuntimeError as exc: print('Capture deferred',str(exc)[:140],flush=True)
back_out()
