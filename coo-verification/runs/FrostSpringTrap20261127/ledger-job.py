from routes import *
from walk import walk
await_ready(lambda s:not s['playing'] and not s['compiling'])
start('start-trade')
current('ledger-job-start',zone='Overworld.17.5.0',x=40,y=14,hp=31)
walk(24,10,'sorter-approach')
keys('C','LeftArrow')
print(call('world-actions','sorter-interact-menu'),flush=True)
