from play_helpers import *
from shutil import copy2
def snap(name):
    current=ROOT/'screens'/'current.png'
    if current.exists():
        current.unlink()
    call('capture')
    for _ in range(45):
        if current.is_file() and current.stat().st_size > 0:
            time.sleep(.13)
            copy2(current,ROOT/'screens'/(name+'.png'))
            return
        time.sleep(.13)
    raise RuntimeError('Unity did not finish the gameplay capture')
def open_cistern():
    keys('C','RightArrow')
    return call('world-actions')
def source(view):
    return next(w for w in view['wells'] if w['BlueprintName']=='Cistern')
def farmer(view):
    return next(f for f in view['farmers'] if f['ID']=='10062')
def distance(person,target):
    return max(abs(person['x']-target['x']),abs(person['y']-target['y']))
