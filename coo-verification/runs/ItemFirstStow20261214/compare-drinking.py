from browse import *
from outfit import close
w='water-skin-comparison'
start(w,'../PackedLoanReturns20261214/bought-satchel')
try:
 pack(w);select(w,'liquid flask');n.cmd(r/'play.py','pick',w,'transfer water to waterskin (3)')
 print('After transfer',state(w)[:220],flush=True);game(w);pack(w);select(w,'waterskin')
 m=next(x for x in state(w).splitlines() if x.startswith('item menu')); print(m,flush=True)
 assert 'drink water (3/3)' in m,m
 n.cmd(r/'play.py','pick',w,'drink water (3/3)');game(w);pack(w);select(w,'waterskin')
 m=next(x for x in state(w).splitlines() if x.startswith('item menu'));assert 'drink water (2/3)' in m,m
 game(w);a=snap_save(w,'comparison-after-drink');e={i:b for i,bp,b in a['entries'].values()};print('After drink',a['metadata']['Turn'], 'flask volume',a['field_ref'](e['52936'],'Volume'),'skin charges',a['field_ref'](e['2122'],'Charges'),flush=True)
finally:n.step(w,'quit')
