from play_helpers import *
m=call('world-actions')
if m['mode']=='Normal':
    keys('C','N')
    m=call('world-actions')
assert m['mode']=='WorldActionMenuOpen',m
target=next(i for i,row in enumerate(m['rows']) if row['Command']=='BakeClay|9873|12')
now=next(i for i,row in enumerate(m['rows']) if row['Display']==m['selected'])
for _ in range(abs(target-now)): keys('DownArrow' if target>now else 'UpArrow')
m=call('world-actions','verified-second-bake-selection')
assert m['selected']==m['rows'][target]['Display'],m
keys('Enter')
time.sleep(.8)
s=call('portable-clay-state','second-bake-retry-result')
print({k:s[k] for k in ('x','y','tick','hp','mode','events','log')},flush=True)
