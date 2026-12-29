from pathlib import Path
import json,subprocess,sys,time

run=Path(__file__).resolve().parent
label='peat-works-repaired'
runner=[sys.executable,str(run/'package-play.py')]
def cmd(*args): return subprocess.check_output(args,cwd=run,text=True).strip()

def take(photo, pid, exe):
    window=cmd(str(run/'owned-input'),'window',pid,exe)
    path=run/photo
    subprocess.run(['/usr/sbin/screencapture','-x','-o','-l',window,str(path)],cwd=run,check=True)
    assert path.is_file() and path.stat().st_size>8192,path

def keys(pid,exe,*keys):
    subprocess.run([str(run/'owned-input'),'keys',pid,exe,*keys],cwd=run,check=True)

subprocess.run(runner+['launch',label],cwd=run,check=True)
file=run/f'process-{label}.json'
p=json.loads(file.read_text());pid=str(p['pid']);exe=p['executable']
try:
    for i in range(12):
        try: take('mac-title.png',pid,exe);break
        except subprocess.CalledProcessError: time.sleep(.25)
    else: raise RuntimeError('No visible owned Mac title frame')
    keys(pid,exe,'C')
    time.sleep(2.4)
    take('mac-01-continued-peat-works.png',pid,exe)
    keys(pid,exe,'C','N','X')
    time.sleep(.6)
    take('mac-02-examine-restored-rig.png',pid,exe)
finally:
    subprocess.run(runner+['stop',label],cwd=run,check=True)
    subprocess.run([sys.executable,str(run/'restore-play-preferences.py')],cwd=run,check=True)
    subprocess.run(runner+['preserve'],cwd=run,check=True)
