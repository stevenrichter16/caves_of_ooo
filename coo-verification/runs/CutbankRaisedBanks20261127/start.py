from play_helpers import *
start('start-rested')
r=call('current','rested-start')
assert r['zone']=='Overworld.15.8.0' and r['hp']==42 and r['tick']==6590,r
print({k:r[k] for k in ('zone','x','y','hp','tick','mode')},flush=True)
keys('LeftShift+Comma')
r=call('current','brine-map')
assert r['zone']=='WorldMap',r
print({k:r[k] for k in ('zone','x','y','hp','tick','mode','contents')},flush=True)
