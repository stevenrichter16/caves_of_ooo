from use import *
from count import summary
w='buyback'
launch(w,'spare-resave')
rows=merchant(w,startAt=None)
if 'timber wall panel' in rows[:rows.index('Sell from your pack')]:
 k=index(rows,'timber wall panel')
 a=step(w,'rep %d Down;tap Enter;tap A'%k,'again')
else:
 a=step(w,'tap PageDown;rep 3 Down;tap Enter;tap A','again')
assert 'Buy 2 / 2 · 14 drams' in a
t=step(w,'tap Y;wait .25','sold')
show(w,'tap Escape;wait .25')
assert 'drams=140' in state(w)
n.archive(w,'buyback-save');finish(w)
launch('buyback-return','buyback-save')
n.archive('buyback-return','buyback-last');finish('buyback-return')
a=summary('buyback-save');b=summary('buyback-last')
assert a==b
ref=summary('match-all-continued')
for k,v in [('player',-12),('seller',12)]:
 assert a[k]['held']==ref[k]['held'] and a[k]['drams']==ref[k]['drams']+v
assert a['loose']==ref['loose']
print('After repurchase and another Continue the merchant and traveler hold the original goods by ID. Balances',a['player']['drams'],a['seller']['drams'])
