from play_helpers import *
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap
try:
    for name,args in [('start-private.py',['fork-wayfarer']),('baseline-route.py',[])]:
        subprocess.run([sys.executable,str(ROOT/name),*args],check=True)
    wet=call('rim-state','visual-wet')
    assert wet['rain'] and wet['tick']==2390 and wet['hp']==40
    snap('01-wet-map')
    keys('RightArrow','DownArrow')
    dry=call('rim-state','visual-dry')
    assert not dry['rain'] and dry['tick']==2410 and dry['position']==[41,14] and dry['hp']==40
    snap('02-dry-flake')
finally:
    s=call('runtime-ready')
    if s['playing'] and s['owned']:
        call('stop','visual-stop')
    await_ready(lambda state:not state['playing'] and state['root'] is None,45)
    call('final-environment','final-editor')
    subprocess.run([sys.executable,str(ROOT/'guard-files.py'),'check'],check=True)
