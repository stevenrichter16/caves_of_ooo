from play import *
from ore_reader import inventory_search,close_inventory
call('refresh','guide-refresh')
time.sleep(2)
await_ready(lambda s:not s['playing'] and not s['compiling'],attempts=36)
start_checkpoint('ShoulderBefore')
state=current('reader-start',zone='Overworld.12.9.0',x=40,y=12,tick=3790)
inventory_search('spring')
keys('F1')
r=call('reader-full','new-spring-trap-guide')
assert r['blueprint']=='SpringTrap',r
flat=' '.join(line['Text'] for line in r['sections'])
assert 'On water, a frost lichen trap makes ice and can freeze whoever springs it.' in flat,flat
assert 'you spring it too' in flat and 'Bare ground is only marked' in flat,flat
capture('07-frost-trap-warning')
close_inventory()
current('reader-no-time',tick=state['tick'])
call('stop','new-reader-cleanup')
await_ready(lambda s:not s['playing'] and not s['compiling'])
print(call('final-environment','final-reader-editor'),flush=True)
