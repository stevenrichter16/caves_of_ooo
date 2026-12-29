from porch import *
w='ret'
log(w,'tap A')
assert 'me=313:' in (r/w/'order.txt').read_text().splitlines()[-1]
rest(w,'paid')
w='check';openat(w,'paid');log(w)
a=reveal(w,'W','again')
print(a[:12]);assert not any('collect delivery payment' in i for i in a)
leave(w);rest(w,'paidagain')
w='second-open';book(w,'open')
