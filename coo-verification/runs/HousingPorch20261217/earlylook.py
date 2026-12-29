from steps import *
from worktest import inv
def printlist(w,label):
 a=inv(w,'workroom',label+'-select')
 assert any('read plan' in s for s in a)
 do(w,'tap Enter;wait .22')
 b=n.snap(w,label)
 print(label,b[4:10],flush=True)
 leave(w);do(w,'wait .1')
w='site-read'
openat(w,'compact-field')
move(w,1,0);gaze(w,'prospective','tap D;tap Numpad3')
move(w,0,0);gaze(w,'other','tap D;tap Numpad3')
assert xy(w)==(34,13)
printlist(w,'carried')
backrow(w);side(w,-1)
move(w,0,0)
printlist(w,'onsite')
gaze(w,'study','rep 2 Numpad7')
gaze(w,'studydoor','rep 2 W')
gaze(w,'studyrear','rep 2 Numpad1')
rest(w,'ten-with-plan')
