from verify import *
w='doused-again'
src='proof-fire-doused'
start(w,src)
try:
 n.archive(w,w+'-saved')
 assert get(src)==get(w+'-saved')
 rows=n.cm(w,'D','continued');print('continued',rows,flush=True)
 assert 'Flame remaining: 0' in ' '.join(rows)
 assert not any('Set ablaze -' in row for row in rows)
 assert any('Soaked' in row for row in rows)
finally:n.step(w,'quit')
