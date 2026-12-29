from refitplay import *
w='south-home'
do(w,'pad South');trace(w)
assert 'door=17654@34,15 closed=False' in held(w)
move(w,0,3);trace(w)
move(w,0,0)
openplan(w,how='pad',tag='reenter')
a=explain(w,'open','pad South;wait .17;pad South')
assert '18 in place' in a and 'Outside step open' in a and 'Door south' in a
leave(w)
move(w,0,1)
a=reveal(w,'S','close')
print(a[:8])
assert 'close door' in a
do(w,'pad South')
move(w,0,0)
trace(w)
assert 'door=17654@34,15 closed=True' in held(w)
rest(w,'south-returned')
