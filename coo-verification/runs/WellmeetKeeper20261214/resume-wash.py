from wash import *
from helpers import open_food
w='oath-and-medicine'
start(w,'forty-five-paid')
st=open_food(w,'healing tonic')
print('tonic action',next(s for s in state(w).splitlines() if s.startswith('item menu')),flush=True)
ops=next(s for s in state(w).splitlines() if s.startswith('item menu')).split(': ',1)[1].split(' | ')
op=next(x for x in ops if x.lower().startswith('drink'))
n.cmd(r/'play.py','pick',w,op);close(w);log(w)
rows=converse(w,'95028','report-to-host');rows=pickline(w,rows,"It's done",'paid-report')
assert '45 drams' in ' '.join(rows);capture(w,'host-after-payment');print('reward',rows,flush=True)
rows=pickline(w,rows,'Collect reward','claimed');close(w);summary(w,'paid-and-reported')
travel(w,0,1);a=summary(w,'wash-after');print('kin afterward',kin(a),flush=True);assert kin(a)==kin(read(r/'wash-before'))
n.step(w,'quit')
