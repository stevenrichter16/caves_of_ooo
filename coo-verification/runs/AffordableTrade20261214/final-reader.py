from store import *
w='final-limited';start(w,'ostrel-eight')
try:
 shop(w);quote(w,'bog sap');n.step(w,'tap A;wait .15;tap F1;wait .2')
 rows=n.snap(w,'details');words=' '.join(rows);assert 'The trader needs 4 more drams' in words and 'Pack weight if funded' in words,words
 capture(w,'corrected-details');n.step(w,'tap Escape;wait .18;tap M;wait .15;tap Y;wait .2');rows=n.snap(w,'sold')
 assert any('Sold 2 for 6 drams' in t for t in rows);game(w);n.archive(w,'final-paid')
finally:n.step(w,'quit')
