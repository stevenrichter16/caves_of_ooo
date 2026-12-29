import navigate as n
w=n.w='paid-final'
n.cmd(n.r/'play.py','start',w,str(n.r.parent/'SumpholdPeatFuel20261213/pest-purse'))
n.step(w,'wait 0.55;tap C;wait 1.1')
d=n.seek('23118');rows=n.chat(w,d,'intro')
rows=n.choose(w,rows,'Is something wrong','offer')
rows=n.choose(w,rows,'see to it','accept')
rows=n.choose(w,rows,'About the east cut','first-offer')
rows=n.choose(w,rows,"Pay the Concord's pest man: 30 drams",'payment')
rows=n.choose(w,rows,'About the east cut','reopened')
assert not any('30 drams' in t for t in rows),rows
assert any('[x] Pay' in t for t in rows),rows
print('Paid once', (n.r/w/'state.txt').read_text().splitlines()[:3], flush=True)
n.step(w,'tap Escape;wait 0.35;tap Period;wait 0.35')
d=n.seek('23118');rows=n.chat(w,d,'after-tick');n.pick(w,rows,'trade')
rows=n.snap(w,'first-local-lot');i=rows.index('dried peat brick')
assert rows[i+1]=='×1',rows[i:i+3]
print('First shelf', rows[i:i+3], flush=True)
n.step(w,'tap Escape;wait 0.25');n.archive(w,'paid-final-stocked');n.step(w,'quit')
