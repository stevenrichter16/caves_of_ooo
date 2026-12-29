from work import *
from start import start
import subprocess
try:
  start('fork-archive','initial-start','Overworld.17.7.0')
  initial=call('timber-and-box','before-harvest')
  assert not any(e['held']=='2699' for e in initial['found']),initial
  walk(28,15,'walk-to-the-old-drying-frame')
  row=choose(work(27,16,'ordinary-frame-harvest'),'Harvest')
  back_out()
  harvested=call('timber-and-box','ordinary-four-timber')
  assert [(e['BlueprintName'],e['units']) for e in harvested['found'] if e['held']=='2699']==[('SalvagedTimber',4)],harvested
  keys('F5')
  subprocess.run([sys.executable,'archive.py','EarnedTimber','initial-start.json','c6079358f8fc4e4d83fd8416612932e3'],
                 check=True,stdout=subprocess.DEVNULL)
  print(harvested,flush=True)
finally:
  if call('runtime-ready')['owned']:
    call('stop')
    await_ready(lambda x:not x['playing'] and x['root'] is None,55)
