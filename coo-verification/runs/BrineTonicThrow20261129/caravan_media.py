from play_helpers import *
from shutil import copy2
def snap(name):
    current=ROOT/'screens'/'current.png'
    if current.exists(): current.unlink()
    call('capture')
    for _ in range(50):
        if current.is_file() and current.stat().st_size>0:
            time.sleep(.14)
            copy2(current,ROOT/'screens'/(name+'.png'))
            return
        time.sleep(.1)
    raise RuntimeError('No captured Unity frame')
