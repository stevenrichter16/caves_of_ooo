from footing import *
before=call('gas-state','new-plume-source')
assert (before['x'],before['y'],before['tick'],before['hp'])==(43,12,3000,40) and before['gas'] is None,before
v=select_ground('RightArrow','new-plume-options')
m=call('gas-menu','new-cloud-status')
assert m['open'] and m['lines']==['Air: poison gas (wear a filter)', 'On the ground: bog mire'],m
print('Field warning',m,flush=True)
snap('01-new-plume-warning')
back_out()
s=call('gas-state','read-without-time')
assert (s['x'],s['y'],s['tick'],s['hp'],s['items'])==(before['x'],before['y'],before['tick'],before['hp'],before['items']),s
