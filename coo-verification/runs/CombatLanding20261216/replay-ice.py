from landplay import *
from lines import look
for idx in range(1,6):
 name='fresh'+str(idx)+'-'
 trail(name,'step')
 z=(r/(name+'step')/'outcome.txt').read_text()
 assert 'You slips' not in z
 if 'You slip on the ice!' in z:
  print('self slide on',name,flush=True)
  break
look('untouched-preview')
trail("fresh-","pull")
trail("fresh-","pad")
