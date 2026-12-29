from shelter import *
from time import sleep
def finish(w):
 n.step(w,'quit')
 sleep(1)
w='intact'
start(w,'packed')
a=fact(w,'still')
assert a.count('17625-CampAwningx1')==1 and a.count('17626-SteamCondenserx1')==1 and 'overhead=False' in a
finish(w)
w='edge'
start(w,'pitched');fact(w,'checked')
sky(w,'S','in','Overhead cover')
move(w,0,-1);turnDoor(w,'W','open','open');move(w,0,-2)
a=fact(w,'threshold')
assert 'overhead=False' in a
sky(w,'A','atdoor','Open sky',True);gaze(w,'within','tap S',True)
move(w,0,-1);sky(w,'W','inside','Overhead cover')
finish(w)
w='frayed'
start(w,'torn')
a=fact(w,'still')
assert 'overhead=False' in a and 'torn=True' in a
sky(w,'S','frayed','Shade only.')
finish(w)
