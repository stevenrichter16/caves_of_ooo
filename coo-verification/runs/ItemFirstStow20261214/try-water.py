from browse import *
from outfit import close
w='try-water-from-the-flask';start(w,'../PackedLoanReturns20261214/bought-satchel')
try:
 pack(w);select(w,'liquid flask')
 info=next(x for x in state(w).splitlines() if x.startswith('item menu'))
 print('flask',info,flush=True);assert 'drink' not in info.lower()
 capture(w,'full-flask-actions');close(w);pack(w);select(w,'waterskin');info=next(x for x in state(w).splitlines() if x.startswith('item menu'));print('empty skin',info,flush=True);capture(w,'waterskin-actions')
finally:n.step(w,'quit')
