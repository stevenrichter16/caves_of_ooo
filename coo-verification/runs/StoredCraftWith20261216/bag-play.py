from craft import *
w='boxed'
start(w,'ordinary')
def stock():return (r/w/'pantry.txt').read_text().splitlines()[-1]
ls=read(w,'expanded','pantry full;tap I;tap Tab;tap Slash;tap B;tap O;tap X;tap Enter;tap Enter;tap F;wait .27;rep 3 Down;tap Enter')
print(stock()[-283:])
assert 'iron spike in camp box' in ls
ls=read(w,'clay','tap Enter;wait .33;rep 3 Down;tap Enter')
print(stock()[-280:])
assert 'fire clay in camp box' in ls and 'Craft with' in ls
prior=stock()
ls=read(w,'browse','tap Down;tap Enter;wait .24;tap Down')
print(ls[-27:])
assert 'Hearth nozzle' in ls and '1 / 2' in ls and 'TAKE 1 TO PACK AND REVIEW' in ls
capture(w,'preview')
ls=read(w,'cancel','tap Escape;wait .21;tap Enter')
assert 'fire clay in camp box' in ls and 'Craft with' in ls and prior==stock()
ls=read(w,'again','pad DpadDown;pad South;wait .2;pad DpadDown')
assert '1 / 2' in ls and prior==stock()
ls=read(w,'review','pad South')
print(ls[-26:]);print(stock()[-269:])
assert 'Hearth nozzle' in ls and '2 / 2' in ls and 'MAKE' in ls
assert 'tick=4310' in oset(w)
capture(w,'ready')
ls=paid(w,'ledger-click MAKE')
assert 'HearthNozzle' in stock() and 'IronSpike' not in stock() and 'FireClay' not in stock()
assert 'tick=4320' in oset(w)
capture(w,'made')
rest(w,'made-save')
again('made-continue','made-save')
print((r/'made-continue'/'pantry.txt').read_text().splitlines()[-1])
