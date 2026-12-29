from hit import *
s=call('census')
if max(abs(s['x']-18),abs(s['y']-7))>1:
    keys('U')
    current('rotling-adjacent-approach')
s=call('census','rotling-before')
print(s['relevant'],flush=True)
fight('37450','controlled-fungal',True)
call('capture-fungal')
