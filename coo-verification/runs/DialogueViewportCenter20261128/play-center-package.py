import json
from pathlib import Path
import subprocess
import sys
import time

running = Path((Path(__file__).resolve().parent/'package-output.txt').read_text().strip())
def call(*args):
    subprocess.run(args,cwd=running,check=True)

call(sys.executable,'package-play.py','launch','centered')
receipt=json.loads((running/'process-centered.json').read_text())
pid=str(receipt['pid'])
binary=receipt['executable']
input_tool=str(running/'route-input')
window=subprocess.check_output([input_tool,'window',pid,binary],text=True).strip()
def keys(*sequence):
    call(input_tool,'keys',pid,binary,*sequence)
try:
    keys('C')
    time.sleep(1.1)
    keys('C','Keypad1')
    time.sleep(.45)
    keys('C')
    time.sleep(2.9)
    keys('A')
    time.sleep(2.9)
    call('/usr/sbin/screencapture','-x','-l',window,'centered-mac-rack.png')
    keys('Escape')
finally:
    call(sys.executable,'package-play.py','stop','centered')
    call(sys.executable,'restore-play-preferences.py')
    call(sys.executable,'package-play.py','preserve')
