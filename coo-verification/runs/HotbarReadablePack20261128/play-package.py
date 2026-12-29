import json
from pathlib import Path
import subprocess
import sys
import time

run=Path(__file__).resolve().parent
build=Path((run/'package-output.txt').read_text().strip())
def call(*args):
    subprocess.run(args, cwd=build, check=True)

call(sys.executable,'package-play.py','launch','readable-pack')
receipt=json.loads((build/'process-readable-pack.json').read_text())
pid,binary=str(receipt['pid']),receipt['executable']
route_input=str(build/'route-input')
window=subprocess.check_output([route_input,'window',pid,binary],text=True).strip()
def keys(*sequence):
    call(route_input,'keys',pid,binary,*sequence)
def still(name):
    call('/usr/sbin/screencapture','-x','-l',window,name)

movie = None
try:
    keys('C')
    time.sleep(1.2)
    still('mac-hotbar-ready.png')
    movie = subprocess.Popen(['/usr/sbin/screencapture','-x','-v','-V','11','-l',window,'mac-ui-walkthrough.mov'],cwd=build)
    time.sleep(1)
    keys('I','Tab')
    time.sleep(2)
    still('mac-inventory-categories.png')
    keys('Down')
    time.sleep(1.5)
    keys('Escape')
    time.sleep(0.7)
    keys('Digit1')
    time.sleep(.7)
    still('mac-hotbar-use.png')
    if movie.wait(timeout=17) != 0:
        print('Screen recording unavailable',flush=True)
finally:
    if movie is not None and movie.poll() is None:
        movie.terminate()
    call(sys.executable,'package-play.py','stop','readable-pack')
    call(sys.executable,'restore-play-preferences.py')
    call(sys.executable,'package-play.py','preserve')
