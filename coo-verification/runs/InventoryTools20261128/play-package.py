import json
from pathlib import Path
import subprocess
import sys
import time

run=Path(__file__).resolve().parent
build=Path((run/'package-output.txt').read_text().strip())
def invoke(*args):
    subprocess.run(args,cwd=build,check=True)
def data(name):
    return json.loads((run/(name+'.json')).read_text())['data']['result']
view=data('live-tools-open')
scraper=data('live-scraper')
tray=data('live-standing-tray')
invoke(sys.executable,'package-play.py','launch','inventory-tools')
p=json.loads((build/'process-inventory-tools.json').read_text())
pid,binary=str(p['pid']),p['executable']
keyboard=str(build/'route-input')
window=subprocess.check_output([keyboard,'window',pid,binary],text=True).strip()
def keys(*sequence):
    invoke(keyboard,'keys',pid,binary,*sequence)
def select(start,end):
    count=end-start
    if count: keys(*(['Down' if count>0 else 'Up']*abs(count)))
def snap(name):
    invoke('/usr/sbin/screencapture','-x','-l',window,name)

movie=None
try:
    keys('C')
    time.sleep(1.4)
    keys('I','Tab','U')
    select(view['cursor'],scraper['cursor'])
    time.sleep(.45)
    snap('mac-tools-scraper.png')
    movie=subprocess.Popen(['/usr/sbin/screencapture','-x','-v','-V','14','-l',window,'mac-tools-walkthrough.mov'],cwd=build)
    time.sleep(2)
    select(scraper['cursor'],tray['cursor'])
    time.sleep(3)
    snap('mac-tools-ready-tray.png')
    keys('Enter')
    time.sleep(2.3)
    snap('mac-tools-world-action.png')
    keys('G')
    time.sleep(1.1)
    snap('mac-tools-gathered.png')
    assert movie.wait(timeout=20)==0
finally:
    if movie is not None and movie.poll() is None: movie.terminate()
    invoke(sys.executable,'package-play.py','stop','inventory-tools')
    invoke(sys.executable,'restore-play-preferences.py')
    invoke(sys.executable,'package-play.py','preserve')
