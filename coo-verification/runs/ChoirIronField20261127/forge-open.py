from routes import *
a=call('census','forge-ready')
assert a['atForge'],a
keys('I')
s=call('inventory-state','forge-inventory')
if s['panel']==1: keys('LeftArrow')
s=call('gear','forge-equipment')
print(s,flush=True)
