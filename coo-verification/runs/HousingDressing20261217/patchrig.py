from passage import *
w='patch'
openat(w,'buyer-use')
a=reveal(w,'Numpad9','rig')
send(w,a,'patch the field')
check(w)
print(state(w).splitlines()[0])
if not state(w).startswith('input=Normal'):
 a=n.snap(w,'proof-options');print(a[:22])
else:print([s for s in state(w).splitlines() if s.startswith('log:')][-3:])
rest(w,'at-rig')
w='renounce'
speak(w)
check(w,'tap W')
print(xy(w))
if xy(w)==(55,5) and 'at=56,4' in info(w):
 a=reveal(w,'Numpad9','proof-cancel');print(a[:21])
 send(w,a,'cancel clay')
 check(w)
 check(w,'tap S;rep 14 Period');trace(w)
 rest(w,'no-sale')
