from travel import *
w='two'
trip(w)
def removeone(w):
 assert 'Take one' in ' '.join(n.snap(w,'check'))
 after(w,'tap Digit1','partial')
 assert now(w)==5180 and 'holds=2702-EmberwheatSeedx1' in held(w) and 'EmberwheatSeedx1' in held(w).split(' box=')[0]
 assert held(w).count('panel=')==15
 assert state(w).startswith('input=Normal')
 rest(w,'one-at-each')
removeone(w)
sleep(1)
w='one'
start(w,'one-at-each')
after(w,'wait .18','returned')
assert now(w)==5180 and 'holds=2702-EmberwheatSeedx1' in held(w)
note=mapnote(w,'one-after-load',True)
assert 'Workshop (box holds 1)' in note and 'Home (box holds 4, camp bench)' in note
resume(w)
lift(w,'D','packed')
assert 'carried=17621 holds=2702-EmberwheatSeedx1' in held(w)
note=mapnote(w,'homeonly')
assert 'Workshop' not in note and 'Home' in note and 'box holds 4' in note
resume(w,'unlisted')
move(w,-4,-7);move(w,0,-3)
turnDoor(w,'S','open','return')
move(w,0,-1)
turnDoor(w,'W','close','home')
move(w,0,0)
after(w,'wait .2','inside')
assert held(w).count('panel=')==15 and 'box=17597 at=44,13 holds=17598-LakePerchx2,9873-LiquidFlaskx1,17602-FireClayx1' in held(w)
assert 'carried=17621 holds=2702-EmberwheatSeedx1' in held(w)
sky(w,'A','homebox','Walls enclose')
rest(w,'back-final')
sleep(1)
w='repack'
start(w,'back-final')
after(w,'wait .2','revisit')
assert held(w).count('panel=')==15 and 'closed=True' in held(w)
assert 'carried=17621 holds=2702-EmberwheatSeedx1' in held(w) and 'box=17597 at=44,13 holds=17598-LakePerchx2' in held(w)
sky(w,'A','homebox','Walls enclose')
closebuild(w)
for w,src,expected in [('pair','named-pair','box holds 1 [seeds]'),('empty','empty-label','empty box [seeds]')]:
 start(w,src);after(w,'wait .2','load')
 note=mapnote(w,'labels',True)
 assert expected in note and 'box holds 4 [pantry]' in note and 'Home' in note
 resume(w,'readback')
 assert expected in next(x for x in reversed(state(w).splitlines()) if x.startswith('log: You keep here'))
 closebuild(w)
