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
invoke(sys.executable,'package-play.py','launch','tool-sections')
p=json.loads((build/'process-tool-sections.json').read_text())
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
    snap('mac-tool-sections-overview.png')
    movie=subprocess.Popen(['/usr/sbin/screencapture','-x','-v','-V','16','-l',window,str(build/'mac-tool-sections-walkthrough.mov')],cwd=build)
    time.sleep(1.1)
    select(view['cursor'],len(view['rows'])-1)
    time.sleep(.8)
    snap('mac-tool-sections-later.png')
    select(len(view['rows'])-1,scraper['cursor'])
    time.sleep(.45)
    snap('mac-tool-sections-scraper.png')
    time.sleep(.8)
    select(scraper['cursor'],tray['cursor'])
    time.sleep(1.5)
    snap('mac-tool-sections-ready-tray.png')
    keys('Enter')
    time.sleep(2.3)
    snap('mac-tool-sections-world-action.png')
    keys('G')
    time.sleep(1.1)
    snap('mac-tool-sections-gathered.png')
    assert movie.wait(timeout=20)==0
finally:
    if movie is not None and movie.poll() is None: movie.terminate()
    invoke(sys.executable,'package-play.py','stop','tool-sections')
    invoke(sys.executable,'restore-play-preferences.py')
    invoke(sys.executable,'package-play.py','preserve')
