import json
from pathlib import Path
import subprocess
import time

receipt=json.loads(Path('process-dialogue.json').read_text())
pid=str(receipt['pid'])
binary=receipt['executable']
window=subprocess.check_output(['./route-input','window',pid,binary],text=True).strip()

def keys(*sequence):
    subprocess.run(['./route-input','keys',pid,binary,*sequence],check=True)

def capture(name):
    subprocess.run(['/usr/sbin/screencapture','-x','-l',window,name],check=True)

keys('C')
time.sleep(3)
capture('03-mac-greeting.png')
keys('A')
time.sleep(3)
capture('04-mac-rack.png')
keys('E')
time.sleep(.8)
capture('05-mac-trade.png')
keys('Escape')
time.sleep(.5)
capture('06-mac-return-world.png')
