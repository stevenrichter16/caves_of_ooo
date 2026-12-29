from steps import *
w='northwork'
openat(w,'ten-with-plan')
assert room.panels(w)==21
remaining(w)
w='northreturn'
openat(w,'northwork-finished')
courtyard(w)
sky(w,'S','fromoutside','Open doorway to the north')
move(w,0,-1);turnDoor(w,'W','close','closed');move(w,0,0)
sky(w,'S','north','Walls enclose')
rest(w,'north-again')
