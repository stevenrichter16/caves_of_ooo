from fire import *
for w in ('self-wade','self-wait'):
 with session(w+'-probe',w+'-save') as j:
  a=phys(j,'arrived')
  z=phys(j,'later','tap Period;wait .55')
  print([l for l in brief(z) if 'You take' in l or 'no longer' in l][-5:],flush=True)
  b=phys(j,'last','tap Period;wait .55')
  print([l for l in brief(b) if 'You take' in l or 'no longer' in l][-5:],flush=True)
