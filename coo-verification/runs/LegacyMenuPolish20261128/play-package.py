import json,subprocess,sys,time
from pathlib import Path
root=Path(__file__).resolve().parent
build=Path((root/'package-output.txt').read_text().strip())
def invoke(*args):
    subprocess.run(args,cwd=build,check=True)
def launch(label):
    invoke(sys.executable,'package-play.py','launch',label)
    p=json.loads((build/f'process-{label}.json').read_text())
    pid,binary=str(p['pid']),p['executable']
    native=str(build/'route-input')
    window=subprocess.check_output([native,'window',pid,binary],text=True).strip()
    return native,pid,binary,window
def tap(*sequence): invoke(native,'keys',pid,binary,*sequence)
def snap(name): invoke('/usr/sbin/screencapture','-x','-l',window,name)
def stop(label):
    invoke(sys.executable,'package-play.py','stop',label)
    invoke(sys.executable,'restore-play-preferences.py')
    invoke(sys.executable,'package-play.py','preserve')
label='ledger-menus'
movie=None
try:
    native,pid,binary,window=launch(label)
    tap('C')
    time.sleep(1.4)
    tap('I','Tab','U','Down','Down','Down','Enter','Down')
    time.sleep(.6)
    snap('mac-01-world-actions.png')
    movie=subprocess.Popen(['/usr/sbin/screencapture','-x','-v','-V','21','-l',window,str(build/'menus-walkthrough.mov')],cwd=build)
    time.sleep(1.7)
    tap('F1')
    time.sleep(2.5)
    snap('mac-02-object-reader.png')
    tap('Escape','Enter')
    time.sleep(1.5)
    snap('mac-gathered.png')
    tap('M')
    time.sleep(2.3)
    snap('mac-03-abilities.png')
    tap('Escape','Escape','Down','Down','Down','Enter')
    time.sleep(2.6)
    snap('mac-04-graphics.png')
    tap('Escape','Escape','Q')
    time.sleep(1.8)
    snap('mac-quest.png')
    tap('Escape')
    assert movie.wait(timeout=28)==0
finally:
    if movie is not None and movie.poll() is None: movie.terminate()
    if (build/f'process-{label}.json').exists(): stop(label)
label='ledger-start-build'
try:
    native,pid,binary,window=launch(label)
    tap('N')
    time.sleep(1.0)
    snap('mac-starting-build.png')
finally:
    if (build/f'process-{label}.json').exists(): stop(label)
