from craft import *
w='result'
ls=visit(w)
assert 'Steam condenser' in ls
read(w,'condenser','ledger-click Steam condenser');capture(w,'choice')
ls=paid(w,'ledger-click MAKE')
capture(w,'product')
assert 'No items match this search' not in ' '.join(ls)
assert 'steam condenser' in ' '.join(ls).lower()
assert 'tick=4340' in oset(w)
p=(r/w/'pantry.txt').read_text().splitlines()[-1]
assert '17603-SteamCondenserx1' in p and '17602-FireClayx1' in p and 'IronSpike' not in p and '15341-FireClay' not in p
rest(w,'product-save');again('product-continue','product-save')
assert p==(r/'product-continue/pantry.txt').read_text().splitlines()[-1]
w='last-wood'
start(w,'../CampBoxWater20261216/bench-stock')
n.step(w,'tap I;rep 4 Tab;tap P;wait .25')
print('Unread',n.snap(w,'before')[-8:],flush=True)
assert 'Read a recipe book' in ' '.join(n.snap(w,'initial'))
n.step(w,'tap Escape;wait .3')
finding(w,'timb','timber')
read(w,'entry','pad DpadDown');capture(w,'entry')
ls=read(w,'browse','pad South');assert 'Rough field haft' in ls and 'Cargo sled' in ls and 'Hand sieve' in ls
read(w,'back','pad East')
assert 'inventory pane=1' in state(w) and 'tick=4300' in oset(w)
read(w,'choose-again','pad South;pad DpadDown;pad South')
ls=paid(w,'pad South');capture(w,'hand-after')
assert '5 / 1' in ls and 'tick=4310' in oset(w)
p=(r/w/'pantry.txt').read_text().splitlines()[-1]
assert 'FieldHaftComponentx1' in p and 'SalvagedTimberx5' in p
rest(w,'final-haft-save');again('final-haft-continue','final-haft-save')
assert p==(r/'final-haft-continue/pantry.txt').read_text().splitlines()[-1]
w='no-station'
visit(w,'../CampChestCooking20261216/water-box')
ls=read(w,'flask','rep 5 Down')
assert 'Tonic flask' in ls and '1 / 1' in ls
before=(r/w/'pantry.txt').read_text().splitlines()[-1]
ls=paid(w);capture(w,'blocked')
assert before==(r/w/'pantry.txt').read_text().splitlines()[-1]
assert 'tick=4290' in oset(w) and 'Stand beside a working forge' in state(w)
n.step(w,'tap Escape;wait .23;quit')
