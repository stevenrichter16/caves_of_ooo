from passage import *
w='receipt'
openat(w,'settled')
check(w)
a=reveal(w,'W','proof-after')
print(a[:25],flush=True)
assert 'coin=16' in info(w) and not any('collect clay payment' in s for s in a)
send(w,a,'take two measures')
check(w)
trace(w)
print(state(w).splitlines()[-4:])
rest(w,'buyer-use')
w='rigagain'
openat(w,'buyer-use')
check(w)
print(held(w)[:301])
assert 'coin=16' in info(w) and '17868-FireClay' in held(w)
a=reveal(w,'Numpad9','proof-repair')
print(a[:30],flush=True)
if any('repair' in s.lower() for s in a):
 send(w,a,'repair')
 check(w)
 print(n.snap(w,'proof-result')[:26] if not state(w).startswith('input=Normal') else state(w).splitlines()[-4:],flush=True)
rest(w,'rig-action')
