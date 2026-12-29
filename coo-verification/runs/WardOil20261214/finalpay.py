from make import *
w='fresh-payment';start(w,'back-at-quiet')
assert sum(v[1] for v in carried('back-at-quiet').values() if v[0]=='WardOil')==3
rows=known(w,'69310','brought');rows=chooseLine(w,rows,'About before the dim','offer')
assert '3 of 3' in ' '.join(rows);rows=chooseLine(w,rows,'Hand over 3 ward oil','exchange')
print(rows,flush=True);joined=' '.join(rows).lower()
assert '[x]' in joined and 'next turn' in joined and 'giving this up' not in joined
close(w);n.archive(w,'paid-on-final');assert carried('paid-on-final')==carried('paid-kelmra');n.step(w,'quit')
